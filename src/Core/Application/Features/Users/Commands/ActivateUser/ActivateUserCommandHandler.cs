using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Users.Commands.ActivateUser
{
    public sealed class ActivateUserCommandHandler(
        IUnitOfWork unitOfWork,
        IAuditContext? auditContext = null) : IRequestHandler<ActivateUserCommand>
    {
        public async Task Handle(ActivateUserCommand request, CancellationToken cts)
        {
            var user =
                await unitOfWork.Repository<User>().GetByIdAsync(request.UserId, cts);

            if (user is null)
                throw new NotFoundException(nameof(User), request.UserId);

            if (user.Type != UserType.Provider)
                throw new BadRequestException("يمكن للإدارة تفعيل حسابات المزوّدين فقط.");

            var actorId = await AuditActorResolver.ResolveRequiredAsync(
                unitOfWork,
                request.AdminId,
                auditContext,
                cts,
                "معرّف الإدارة (AdminId) مطلوب لتفعيل الحساب.");

            user.Unfreeze();

            var log = new AuditLog
            {
                EntityName = EntityName.User,
                EntityId = user.UserId,
                Action = ActionType.Activate,
                Reason = "تفعيل الحساب بواسطة الإدارة",
                PerformedById = actorId,
                IsSelfAction = false,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);
            await unitOfWork.CompleteAsync(cts);
        }
    }
}
