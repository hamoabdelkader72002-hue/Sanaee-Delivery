

using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.ProviderCategories.Commands.CreateProviderCategory
{
    public sealed class CreateProviderCategoryCommandHandler(IUnitOfWork unitOfWork) :
        IRequestHandler<CreateProviderCategoryCommand, int>
    {
        public async Task<int> Handle(CreateProviderCategoryCommand request, CancellationToken cts)
        {
            var provider = await unitOfWork.Repository<Provider>()
                .GetQueryable()
                .Include(p => p.ProviderDocuments)
                .FirstOrDefaultAsync(p => p.ProviderId == request.ProviderId, cts)
                ?? throw new NotFoundException(nameof(Provider), request.ProviderId);

            // لا يُسمح بإضافة تصنيف إلا للمزوّد الموثّق بالكامل:
            // المستندات الثلاثة (الرقم القومي + الفيش + تصريح العمل) معتمدة جميعها من الإدارة.
            if (!provider.IsVerified())
            {
                throw new BadRequestException(
                    "لا يمكن إضافة تصنيف جديد قبل اعتماد جميع مستندات التوثيق (الرقم القومي والفيش وتصريح العمل). " +
                    "ارفع المستندات الناقصة وانتظر موافقة الإدارة.",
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
                    pc.ProviderId == request.ProviderId &&
                    pc.CategoryId == request.CategoryId, cts);

            if (alreadyHasCategory)
                throw new ConflictException("هذا التصنيف مضاف بالفعل إلى حسابك.");

            var providerCategory = new ProviderCategory
            {
                YearsOfExperience = request.YearsOfExperience,
                ProviderId = request.ProviderId,
                CategoryId = request.CategoryId
            };

            await unitOfWork.Repository<ProviderCategory>().AddAsync(providerCategory, cts);

            // إضافة التصنيف لا تنتظر اعتماد تصريح العمل؛ يُنشأ المستند بحالة Pending
            // ويظل التصنيف قائمًا، لكن لا يمكن تقديم عروض عليه حتى تعتمد الإدارة التصريح.
            var workPermit = ProviderDocument.Create(
                DocumentType.WorkPermit,
                request.DocumentUrl,
                request.ProviderId,
                request.CategoryId);

            await unitOfWork.Repository<ProviderDocument>().AddAsync(workPermit, cts);
            await unitOfWork.CompleteAsync(cts);

            return providerCategory.ProviderCategoryId;
        }
    }
}
