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

namespace Core.Application.Features.Categories.Commands.DeleteCategory
{
    public sealed class DeleteCategoryCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditContext? auditContext = null) : IRequestHandler<DeleteCategoryCommand>
    {
        public async Task Handle(DeleteCategoryCommand request, CancellationToken cts)
        {
            var currentUserId = currentUser.GetRequiredUserId();

            if (!currentUser.IsInRole(nameof(UserType.Admin)))
                throw new ForbiddenAccessException("لا تملك صلاحية الوصول إلى هذه العملية.");

            var category =
                await unitOfWork.Repository<Category>().GetByIdAsync(request.CategoryId, cts);

            if (category is null)
                throw new NotFoundException(nameof(Category), request.CategoryId);

            var actorId = await AuditActorResolver.ResolveRequiredAsync(
                unitOfWork,
                currentUserId,
                auditContext,
                cts,
                "معرّف الإدارة (AdminId) مطلوب لحذف التصنيف.");

            // عند حذف فئة تصبح فئاتها الفرعية فئات رئيسية (غير تابعة لأحد)،
            // وإلا بقيت مربوطة بفئة محذوفة فتظهر لاحقًا معلّقة أو تابعة لفئة خاطئة.
            // IgnoreQueryFilters حتى تشمل الفئات الفرعية المحذوفة أيضًا (حتى لا تعود مربوطة عند استعادتها).
            var children = await unitOfWork.Repository<Category>()
                                            .GetQueryable()
                                            .IgnoreQueryFilters()
                                            .Where(c => c.ParentCategoryId == category.CategoryId)
                                            .ToListAsync(cts);

            foreach (var child in children)
                child.ParentCategoryId = null;

            category.MarkAsDelete();

            unitOfWork.Repository<Category>().Delete(category);

            var log = new AuditLog
            {
                EntityName = EntityName.Category,
                EntityId = category.CategoryId,
                Action = ActionType.Delete,
                Reason = $"حذف التصنيف: {category.Name}",
                PerformedById = actorId,
                IsSelfAction = false,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);
            await unitOfWork.CompleteAsync(cts);
        }
    }
}
