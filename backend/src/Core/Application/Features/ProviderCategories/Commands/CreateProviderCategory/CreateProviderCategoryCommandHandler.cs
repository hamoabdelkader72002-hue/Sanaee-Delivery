using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.ProviderCategories.Commands.CreateProviderCategory
{
    public sealed class CreateProviderCategoryCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser) :
        IRequestHandler<CreateProviderCategoryCommand, int>
    {
        public async Task<int> Handle(CreateProviderCategoryCommand request, CancellationToken cts)
        {
            var currentProviderId = await OwnershipGuard.ResolveProviderIdAsync(unitOfWork, currentUser, cts);

            if (request.ProviderId != currentProviderId)
                throw new ForbiddenAccessException("لا تملك صلاحية إضافة تخصص لمزوّد آخر.");

            var provider = await unitOfWork.Repository<Provider>()
                .GetQueryable()
                .Include(p => p.ProviderDocuments)
                .FirstOrDefaultAsync(p => p.ProviderId == currentProviderId, cts)
                ?? throw new NotFoundException(nameof(Provider), currentProviderId);

            // لا يُسمح بإضافة تخصص جديد إلا لمزوّد موثّق (المستندات الأساسية الثلاثة معتمدة).
            if (!provider.IsVerified())
            {
                throw new BadRequestException(
                    "لا يمكن إضافة تخصص جديد قبل توثيق الحساب (الرقم القومي، صحيفة الحالة الجنائية، وتصريح العمل). " +
                    "أكمل توثيق مستنداتك الأساسية أولًا ثم أضف التخصص.",
                    "PROVIDER_NOT_VERIFIED");
            }

            var categoryExists = await unitOfWork.Repository<Category>()
                .GetQueryable()
                .AnyAsync(c => c.CategoryId == request.CategoryId, cts);

            if (!categoryExists)
                throw new NotFoundException(nameof(Category), request.CategoryId);

            var alreadyHasCategory = await unitOfWork.Repository<ProviderCategory>()
                .GetQueryable()
                .AnyAsync(pc =>
                    pc.ProviderId == currentProviderId &&
                    pc.CategoryId == request.CategoryId, cts);

            if (alreadyHasCategory)
                throw new ConflictException("هذا التخصص مضاف بالفعل إلى حسابك.");

            var providerCategory = new ProviderCategory
            {
                YearsOfExperience = request.YearsOfExperience,
                ProviderId = currentProviderId,
                CategoryId = request.CategoryId
            };

            await unitOfWork.Repository<ProviderCategory>().AddAsync(providerCategory, cts);

            // إنشاء تصريح عمل خاص بالتصنيف الجديد بحالة Pending
            // ولا يؤثر على توثيق الحساب الأساسي.
            var workPermit = ProviderDocument.Create(
                DocumentType.WorkPermit,
                request.DocumentUrl,
                currentProviderId,
                request.CategoryId);

            await unitOfWork.Repository<ProviderDocument>().AddAsync(workPermit, cts);
            await unitOfWork.CompleteAsync(cts);

            return providerCategory.ProviderCategoryId;
        }
    }
}