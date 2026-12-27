using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Application.Common.Contracts;

namespace Core.Application.Features.Categories.Commands.DeactivateCategory
{
    public sealed class DeactivateCategoryCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditContext? auditContext = null) : IRequestHandler<DeactivateCategoryCommand>
    {
        public async Task Handle(DeactivateCategoryCommand request, CancellationToken cts)
        {
            var currentUserId = currentUser.GetRequiredUserId();

            if (!currentUser.IsInRole(nameof(UserType.Admin)))
                throw new ForbiddenAccessException("لا تملك صلاحية الوصول إلى هذه العملية.");

            var category = await unitOfWork.Repository<Category>()
                                           .GetQueryable()
                                           .IgnoreQueryFilters()
                                           .FirstOrDefaultAsync(c => c.CategoryId == request.CategoryId, cts);

            if (category is null)
                throw new NotFoundException(nameof(Category), request.CategoryId);

            var actorId = await AuditActorResolver.ResolveRequiredAsync(
                unitOfWork,
                currentUserId,
                auditContext,
                cts,
                "معرّف الإدارة (AdminId) مطلوب لتعطيل التصنيف.");

            category.Freeze();

            var log = new AuditLog
            {
                EntityName = EntityName.Category,
                EntityId = category.CategoryId,
                Action = ActionType.DeActivate,
                Reason = "تعطيل التصنيف بواسطة الإدارة",
                PerformedById = actorId,
                IsSelfAction = false,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);
            await unitOfWork.CompleteAsync(cts);
        }
    }
}
