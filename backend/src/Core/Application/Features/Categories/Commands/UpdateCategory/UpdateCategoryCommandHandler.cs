using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Application.Common.Contracts;

namespace Core.Application.Features.Categories.Commands.UpdateCategory
{
    public sealed class UpdateCategoryCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IAuditContext? auditContext = null

        ) : IRequestHandler<UpdateCategoryCommand>
    {
        public async Task Handle(UpdateCategoryCommand request, CancellationToken cts)
        {
            var currentUserId = currentUser.GetRequiredUserId();

            if (!currentUser.IsInRole(nameof(UserType.Admin)))
                throw new ForbiddenAccessException("لا تملك صلاحية الوصول إلى هذه العملية.");

            var category = await unitOfWork.Repository<Category>().GetByIdAsync(request.CategoryId, cts);

            if (category is null)
                throw new NotFoundException(nameof(Category), request.CategoryId);

            var actorId = await AuditActorResolver.ResolveRequiredAsync(
                unitOfWork,
                currentUserId,
                auditContext,
                cts,
                "معرّف الإدارة (AdminId) مطلوب لتعديل التصنيف.");

            if (!string.IsNullOrWhiteSpace(request.dto.Name))
                category.Name = request.dto.Name;

            if (!string.IsNullOrWhiteSpace(request.dto.Description))
                category.Description = request.dto.Description;

            if (!string.IsNullOrWhiteSpace(request.dto.IconUrl))
                category.IconUrl = request.dto.IconUrl;

            // القيمة null تعني «فئة رئيسية» (إزالة الفئة الأم) وليست «اتركها كما هي».
            category.ParentCategoryId = request.dto.ParentCategoryId;

            var log = new AuditLog
            {
                EntityName = EntityName.Category,
                EntityId = category.CategoryId,
                Action = ActionType.Update,
                Reason = $"تعديل بيانات التصنيف: {category.Name}",
                PerformedById = actorId,
                IsSelfAction = false,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);
            await unitOfWork.CompleteAsync(cts);
        }
    }
}
