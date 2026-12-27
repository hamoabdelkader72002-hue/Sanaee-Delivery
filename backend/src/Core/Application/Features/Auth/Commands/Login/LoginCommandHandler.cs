using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Security;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Logging;
using Core.Application.Common.Settings;
using Core.Application.Common.Utilities;
using Core.Application.Features.Auth.Dtos;
using Core.Application.Resources;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Core.Application.Features.Auth.Commands.Login
{
    public sealed class LoginCommandHandler(
            IUnitOfWork unitOfWork,
            IBlindIndexService blindIndexer,
            IPasswordHasher hasher,
            ITokenService tokenService,
            IAuditContext auditContext,
            IOptions<AuthLockoutSettings> lockoutOptions,
            ILogger<LoginCommandHandler> logger

        ) : IRequestHandler<LoginCommand, AuthResultDto>
    {
        private readonly AuthLockoutSettings _lockout = lockoutOptions.Value;

        public async Task<AuthResultDto> Handle(LoginCommand request, CancellationToken cts)
        {
            var input = request.EmailOrPhone.Trim();
            bool isEmail = input.Contains('@');

            User? user;

            if(isEmail)
            {

                var email = input.ToLowerInvariant();
                user = await unitOfWork.Repository<User>()
                    .GetQueryable()
                    .Include(u => u.Provider)
                    .FirstOrDefaultAsync(u => u.Email.ToLower() == email, cts);
            }
            else
            {
                var phone = PhoneNumberNormalizer.NormalizeOrThrow(input);
                var hash = blindIndexer.Compute(phone);

                var phoneRow = await unitOfWork.Repository<UserPhone>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(p => p.PhoneNumberHash == hash, cts);

                user = phoneRow is null ? null
                    : await unitOfWork.Repository<User>()
                    .GetQueryable()
                    .Include(u => u.Provider)
                    .FirstOrDefaultAsync(u => u.UserId == phoneRow.UserId, cts);
            }

            var now = SystemClock.UtcNow;

            if (user is not null && user.LockoutEnd is DateTime lockEnd && lockEnd > now)
            {
                // تحقق وهمي لتفادي فرق التوقيت + رسالة عامة (لا نكشف أن الحساب مقفل)
                hasher.VerifyDummy(request.Password);
                throw new UnauthorizedException(ErrorMessages.InvalidCredentials);
            }

            if (user is null)
            {
                hasher.VerifyDummy(request.Password);
                throw new UnauthorizedException(ErrorMessages.InvalidCredentials);
            }



            if(!hasher.Verify(request.Password, user.HashedPassword))
            {
                user.FailedLoginCount++;

                var lockedNow = false;
                if (user.FailedLoginCount >= _lockout.MaxFailedAttempts)
                {
                    user.LockoutEnd = now.AddMinutes(_lockout.LockoutMinutes);
                    user.FailedLoginCount = 0; // بعد انتهاء القفل يبدأ العدّ من جديد
                    lockedNow = true;
                }

                await unitOfWork.Repository<AuditLog>().AddAsync(new AuditLog
                {
                    EntityName = EntityName.User,
                    EntityId = user.UserId,
                    Action = ActionType.LoginFailed,
                    Reason = "البريد الالكتروني او كلمة المرور غير صحيحة",
                    CreatedDate = now,
                    PerformedById = user.UserId,
                    IsSelfAction = true,
                }.WithRequestContext(auditContext), cts);

                logger.LogWarning(
                    SecurityLogEvents.LoginFailed,
                    "فشل تسجيل الدخول للمستخدم {UserId}. IP={IpAddress}",
                    user.UserId, auditContext.IpAddress);

                if (lockedNow)
                {
                    await unitOfWork.Repository<AuditLog>().AddAsync(new AuditLog
                    {
                        EntityName = EntityName.User,
                        EntityId = user.UserId,
                        Action = ActionType.AccountLocked,
                        Reason = "قفل الحساب مؤقتًا بعد تجاوز عدد محاولات الدخول الفاشلة",
                        CreatedDate = now,
                        PerformedById = user.UserId,
                        IsSelfAction = true,
                    }.WithRequestContext(auditContext), cts);

                    logger.LogWarning(
                        SecurityLogEvents.AccountLocked,
                        "قفل الحساب {UserId} لمدة {LockoutMinutes} دقيقة. IP={IpAddress}",
                        user.UserId, _lockout.LockoutMinutes, auditContext.IpAddress);
                }

                await unitOfWork.CompleteAsync(cts);

                throw new UnauthorizedException(ErrorMessages.InvalidCredentials);
            }

            if (!user.IsActive)
                throw new ForbiddenAccessException();

            // ترقية شفافة للتجزئات القديمة (10,000 تكرار) إلى الصيغة الحديثة (600,000).
            if (hasher.NeedsRehash(user.HashedPassword))
                user.HashedPassword = hasher.Hash(request.Password);

            if (string.IsNullOrWhiteSpace(user.SecurityStamp))
                user.SecurityStamp = Guid.NewGuid().ToString("N");

            var providerId = user.Provider?.ProviderId;

            var refresh = tokenService.CreateRefreshToken(user);
            now = SystemClock.UtcNow;

            var row = new RefreshToken
            {
                RefreshTokenId = Guid.NewGuid(),
                UserId = user.UserId,
                TokenHash = refresh.TokenHash,
                CreatedAt = now,
                ExpiredAt = refresh.ExpiresAtUtc,
                Description = Truncate(auditContext?.UserAgent, 256)
            };

            // التوكن مرتبط بجلسة الـ Refresh Token (sid) وبـ SecurityStamp (stamp).
            var access = tokenService.CreateAccessToken(user, providerId, row.RefreshTokenId);

            user.LastLoginAt = now;

            await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                await unitOfWork.Repository<Core.Domain.Entities.RefreshToken>().AddAsync(row, ct);

                await unitOfWork.Repository<AuditLog>().AddAsync(new AuditLog
                {
                    EntityName = EntityName.User,
                    EntityId = user.UserId,
                    Action = ActionType.LoginSucceeded,
                    Reason = "تسجيل دخول ناجح",
                    PerformedById = user.UserId,
                    IsSelfAction = true,
                    CreatedDate = now
                }.WithRequestContext(auditContext), ct);

                logger.LogInformation(
                    SecurityLogEvents.LoginSucceeded,
                    "تسجيل دخول ناجح للمستخدم {UserId} بدور {Role}. IP={IpAddress}",
                    user.UserId, user.Type, auditContext?.IpAddress);

                user.FailedLoginCount = 0;
                user.LockoutEnd = null;

                await unitOfWork.CompleteAsync(ct);
            }, cts);

            return new AuthResultDto(
                access.Token,
                access.ExpiresAtUtc,
                refresh.Token,
                refresh.ExpiresAtUtc,
                user.UserId,
                user.Type,
                $"{user.FirstName} {user.LastName}"
            );
        }

        private static string? Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrEmpty(value))
                return value;

            return value.Length <= maxLength ? value : value[..maxLength];
        }
    }
}
