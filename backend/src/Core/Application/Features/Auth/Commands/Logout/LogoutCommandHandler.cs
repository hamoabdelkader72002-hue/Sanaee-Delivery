using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Security;
using Core.Application.Common.Logging;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Core.Application.Features.Auth.Commands.Logout
{
    public sealed class LogoutCommandHandler(
        IUnitOfWork unitOfWork,
        IAuditContext auditContext,
        ITokenService tokenService,
        ILogger<LogoutCommandHandler> logger
    ) : IRequestHandler<LogoutCommand>
    {
        public async Task Handle(LogoutCommand request, CancellationToken cts)
        {
            var hash = tokenService.HashRefreshToken(request.RefreshToken);

            var row = await unitOfWork.Repository<RefreshToken>()
                .GetQueryable()
                .FirstOrDefaultAsync(rt => rt.TokenHash == hash, cts);

            // Idempotent: توكن غير موجود أو مُبطل مسبقًا ⇒ لا شيء نفعله
            if (row is not { RevokedAt: null })
                return;

            var now = SystemClock.UtcNow;
            row.RevokedAt = now;

            await unitOfWork.Repository<AuditLog>().AddAsync(new AuditLog
            {
                EntityName = EntityName.User,
                EntityId = row.UserId,
                Action = ActionType.Logout,
                Reason = "تسجيل خروج",
                CreatedDate = now,
                PerformedById = row.UserId,
                IsSelfAction = true,
            }.WithRequestContext(auditContext), cts);

            await unitOfWork.CompleteAsync(cts);

            logger.LogInformation(
                SecurityLogEvents.Logout,
                "تسجيل خروج المستخدم {UserId}. IP={IpAddress}",
                row.UserId, auditContext.IpAddress);
        }
    }
}