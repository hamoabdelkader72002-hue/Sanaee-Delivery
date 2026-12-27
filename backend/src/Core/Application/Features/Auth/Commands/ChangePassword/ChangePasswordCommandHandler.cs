using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Security;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Logging;
using Core.Application.Resources;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Core.Application.Features.Auth.Commands.ChangePassword
{
    public sealed class ChangePasswordCommandHandler(
        IUnitOfWork unitOfWork,
        IPasswordHasher hasher,
        IAuditContext auditContext,
        ILogger<ChangePasswordCommandHandler> logger

    ) : IRequestHandler<ChangePasswordCommand>
    {
        public async Task Handle(ChangePasswordCommand request, CancellationToken cts)
        {
            var user = await unitOfWork.Repository<User>().GetByIdAsync(request.UserId, cts);

            if(user is null)
            {
                throw new NotFoundException(nameof(User), request.UserId);
            }

            bool verified = hasher.Verify(request.OldPassword, user.HashedPassword);

            if (!verified)
                throw new BadRequestException(ErrorMessages.WrongPassowrd);

            var now = SystemClock.UtcNow;

            user.HashedPassword = hasher.Hash(request.NewPassword);
            user.SecurityStamp = Guid.NewGuid().ToString("N"); // يبطل الجلسات فورًا

            await unitOfWork.Repository<RefreshToken>()
                .GetQueryable()
                .Where(t => t.UserId == user.UserId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), cts);

            await unitOfWork.Repository<AuditLog>().AddAsync(new AuditLog
            {
                EntityName = EntityName.User,
                EntityId = user.UserId,
                Action = ActionType.PasswordChanged,
                Reason = "تغيير كلمة المرور",
                PerformedById = user.UserId,
                IsSelfAction = true,
                CreatedDate = now
            }.WithRequestContext(auditContext), cts);

            unitOfWork.Repository<User>().Update(user);
            await unitOfWork.CompleteAsync(cts);

            logger.LogInformation(
                SecurityLogEvents.PasswordChanged,
                "تغيير كلمة المرور للمستخدم {UserId}. IP={IpAddress}",
                user.UserId, auditContext.IpAddress);
        }
    }
}
