using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Users.Commands.DeActivateUser;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;

namespace Application.Features.Users.Commands.DeActivateUser
{
    public sealed class DeActivateUserCommandHandler(
        IUnitOfWork unitOfWork,
        IAuditContext? auditContext = null) : IRequestHandler<DeActivateUserCommand>
    {
        public async Task Handle(DeActivateUserCommand request, CancellationToken cts)
        {
            var user =
                await unitOfWork.Repository<User>().GetByIdAsync(request.UserId, cts);

            if (user is null)
                throw new NotFoundException(nameof(User), request.UserId);

            if (user.Type != UserType.Provider)
                throw new BadRequestException("يمكن للإدارة تعطيل حسابات المزوّدين فقط.");

            var actorId = await AuditActorResolver.ResolveRequiredAsync(
                unitOfWork,
                request.AdminId,
                auditContext,
                cts,
                "معرّف الإدارة (AdminId) مطلوب لتعطيل الحساب.");

            user.Freeze();

            var log = new AuditLog
            {
                EntityName = EntityName.User,
                EntityId = user.UserId,
                Action = ActionType.DeActivate,
                Reason = "تعطيل الحساب بواسطة الإدارة",
                PerformedById = actorId,
                IsSelfAction = false,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);
            await unitOfWork.CompleteAsync(cts);
        }
    }
}
