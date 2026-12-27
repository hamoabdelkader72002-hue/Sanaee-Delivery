using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Security;
using Core.Application.Common.Errors;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Logging;
using Core.Application.Features.Auth.Dtos;
using Core.Application.Resources;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Core.Application.Features.Auth.Commands.RefreshTokens
{
    public sealed class RefreshTokensCommandHandler(
            IUnitOfWork unitOfWork,
            ITokenService tokenService,
            IAuditContext auditContext,
            ILogger<RefreshTokensCommandHandler> logger

        ) : IRequestHandler<RefreshTokensCommand, AuthResultDto>
    {
        public async Task<AuthResultDto> Handle(RefreshTokensCommand request, CancellationToken cts)
        {
            // 1) التحقق من صيغة التوكن
            if (!tokenService.TryParseRefreshToken(request.RefreshToken, out var payload)
                || payload is null)
                throw new UnauthorizedException(
                    ErrorMessages.RefreshTokenInvalid,
                    ErrorCodes.RefreshTokenInvalid);

            // 2) البحث بالـHash
            var hash = tokenService.HashRefreshToken(request.RefreshToken);

            var row = await unitOfWork.Repository<RefreshToken>()
                .GetQueryable()
                .FirstOrDefaultAsync(t => t.TokenHash == hash, cts);

            if (row is null)
                throw new UnauthorizedException(
                    ErrorMessages.RefreshTokenInvalid,
                    ErrorCodes.RefreshTokenInvalid);

            // 3) إعادة استخدام توكن مُبطل سابقًا
            if (row.RevokedAt is not null)
            {
                await RevokeAllAsync(row.UserId, cts);

                var revokedUser = await unitOfWork.Repository<User>().GetByIdAsync(row.UserId, cts);
                if (revokedUser is not null)
                    revokedUser.SecurityStamp = Guid.NewGuid().ToString("N");

                await AddAuditAsync(
                    row.UserId,
                    ActionType.RefreshTokenReused,
                    "إعادة استخدام Refresh Token",
                    cts);

                await unitOfWork.CompleteAsync(cts);

                logger.LogWarning(
                    SecurityLogEvents.RefreshTokenReused,
                    "إعادة استخدام Refresh Token للمستخدم {UserId}. IP={IpAddress}",
                    row.UserId, auditContext.IpAddress);

                throw new UnauthorizedException(
                    ErrorMessages.RefreshTokenInvalid,
                    ErrorCodes.RefreshTokenReused);
            }

            // 4) انتهاء الصلاحية
            if (row.ExpiredAt <= SystemClock.UtcNow)
                throw new UnauthorizedException(
                    ErrorMessages.RefreshTokenExpired,
                    ErrorCodes.RefreshTokenExpired);

            // 5) التحقق من المستخدم
            if (row.UserId != payload.UserId)
                throw new UnauthorizedException(
                    ErrorMessages.RefreshTokenInvalid,
                    ErrorCodes.RefreshTokenInvalid);

            var user = await unitOfWork.Repository<User>()
                .GetQueryable()
                .Include(u => u.Provider)
                .FirstOrDefaultAsync(u => u.UserId == row.UserId, cts);

            if (user is null || !user.IsActive)
                throw new UnauthorizedException(
                    ErrorMessages.RefreshTokenInvalid,
                    ErrorCodes.RefreshTokenInvalid);

            if (!string.Equals(user.SecurityStamp, payload.SecurityStamp, StringComparison.Ordinal))
                throw new UnauthorizedException(
                    ErrorMessages.RefreshTokenInvalid,
                    ErrorCodes.RefreshTokenInvalid);

            // 6) التدوير (Rotation)
            var now = SystemClock.UtcNow;

            var newRefresh = tokenService.CreateRefreshToken(user);
            var newRow = new RefreshToken
            {
                RefreshTokenId = Guid.NewGuid(),
                UserId = user.UserId,
                TokenHash = newRefresh.TokenHash,
                CreatedAt = now,
                ExpiredAt = newRefresh.ExpiresAtUtc,
                Description = Truncate(auditContext?.UserAgent, 256)
            };

            var reuseDetected = false;

            await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                // استحواذ ذرّي على التوكن: ينجح لطلب واحد فقط
                var claimed = await unitOfWork.Repository<RefreshToken>()
                    .GetQueryable()
                    .Where(t => t.RefreshTokenId == row.RefreshTokenId && t.RevokedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);

                if (claimed == 1)
                {
                    await unitOfWork.Repository<RefreshToken>().AddAsync(newRow, ct);

                    // الصف القديم هو الذي يشير إلى التوكن الذي حلّ محلّه.
                    row.ReplacedByTokenId = newRow.RefreshTokenId;

                    await AddAuditAsync(
                        newRow.UserId,
                        ActionType.TokenRefreshed,
                        "تجديد الجلسة",
                        ct);

                    await unitOfWork.CompleteAsync(ct);
                    return;
                }

                // خسر السباق (طلب متزامن) ⇒ اعتبرها إعادة استخدام
                await RevokeAllAsync(row.UserId, ct);

                var racedUser = await unitOfWork.Repository<User>().GetByIdAsync(row.UserId, ct);
                if (racedUser is not null)
                    racedUser.SecurityStamp = Guid.NewGuid().ToString("N");

                await AddAuditAsync(
                    row.UserId,
                    ActionType.RefreshTokenReused,
                    "إعادة استخدام Refresh Token",
                    ct);

                await unitOfWork.CompleteAsync(ct);
                reuseDetected = true;
            }, cts);

            // نرمي بعد commit المعاملة حتى لا تُلغى عملية الإبطال
            if (reuseDetected)
            {
                logger.LogWarning(
                    SecurityLogEvents.RefreshTokenReused,
                    "إعادة استخدام Refresh Token للمستخدم {UserId}. IP={IpAddress}",
                    row!.UserId, auditContext?.IpAddress);

                throw new UnauthorizedException(
                    ErrorMessages.RefreshTokenInvalid,
                    ErrorCodes.RefreshTokenReused);
            }

            var access = tokenService.CreateAccessToken(user, user.Provider?.ProviderId, newRow.RefreshTokenId);

            return new AuthResultDto
            (
                access.Token,
                access.ExpiresAtUtc,
                newRefresh.Token,
                newRefresh.ExpiresAtUtc,
                user.UserId,
                user.Type,
                $"{user.FirstName} {user.LastName}"
            );
        }

        private async Task RevokeAllAsync(int userId, CancellationToken ct)
        {
            var now = SystemClock.UtcNow;

            await unitOfWork.Repository<RefreshToken>()
                .GetQueryable()
                .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiredAt > now)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(t => t.RevokedAt, now), ct);
        }

        private static string? Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrEmpty(value))
                return value;

            return value.Length <= maxLength ? value : value[..maxLength];
        }

        private async Task AddAuditAsync(
            int userId,
            ActionType type,
            string reason,
            CancellationToken cts)
        {
            var log = new AuditLog
            {
                EntityName = EntityName.User,
                EntityId = userId,
                Action = type,
                Reason = reason,
                CreatedDate = SystemClock.UtcNow,
                PerformedById = userId,
                IsSelfAction = true,
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);
        }
    }
}