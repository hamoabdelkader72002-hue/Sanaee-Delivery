using Core.Domain.Time;


using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Offers.Commands.CreateOffer
{
    public sealed class CreateOfferCommandHandler(IUnitOfWork unitOfWork) :
        IRequestHandler<CreateOfferCommand, int>
    {
        public async Task<int> Handle(CreateOfferCommand request, CancellationToken cts)
        {
            var provider = await unitOfWork.Repository<Provider>()
                                           .GetQueryableAsSplitQuery()
                                           .Include(x => x.ProviderDocuments)
                                           .Include(x => x.ProviderCategories)
                                           .Include(x => x.User)
                                           .FirstOrDefaultAsync(x => x.ProviderId == request.providerId, cts);

            if (provider is null)
                throw new NotFoundException(nameof(Provider), request.providerId);

            if (!provider.IsAvailable || !provider.Verified || !provider.User.IsActive)
                throw new ForbiddenAccessException("حساب الفني غير نشط او موقوف الان");


            var order = await unitOfWork.Repository<Order>().GetByIdAsync(request.orderId, cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), request.orderId);

            if (order.Status != OrderStatus.Pending)
                throw new BadRequestException("الطلب لم يعد في قائمة الانتظار");

            if (!provider.ProviderCategories.Any(pc => pc.CategoryId == order.CategoryId))
                throw new BadRequestException("هذا الطلب غير مناسب للخدمة التي تقدمها");

            // لا يمكن تقديم عرض على تصنيف قبل اعتماد تصريح العمل الخاص بهذا التصنيف.
            if (!provider.HasApprovedWorkPermitFor(order.CategoryId))
            {
                throw new BadRequestException(
                    "لا يمكن تقديم عرض على هذا التصنيف قبل اعتماد تصريح العمل الخاص به من الإدارة.",
                    "CATEGORY_WORK_PERMIT_REQUIRED");
            }

            // قبل السماح بعرض جديد، نغلق أي عرض معلّق انتهت صلاحيته لنفس المزوّد والطلب
            // حتى لا يمنعه الفهرس الفريد من التقديم مرة أخرى.
            var now = SystemClock.UtcNow;
            await unitOfWork.Repository<Offer>()
                .GetQueryable()
                .IgnoreQueryFilters()
                .Where(x =>
                    x.ProviderId == request.providerId &&
                    x.OrderId == request.orderId &&
                    x.Status == OfferStatus.Pending &&
                    x.ExpiresAt != null &&
                    x.ExpiresAt <= now)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, OfferStatus.Expired)
                    .SetProperty(x => x.UpdatedAt, now), cts);

            var hasActiveOffer = await unitOfWork.Repository<Offer>()
                                                 .GetQueryable()
                                                 .AnyAsync(x =>
                                                                x.ProviderId == request.providerId &&
                                                                x.OrderId == request.orderId &&
                                                                x.Status == OfferStatus.Pending,
                                                                cts);
            if (hasActiveOffer)
                throw new BadRequestException("هذا الفني بالفعل لديه عرض مقدم علي هذا الطلب ");


            var offer = Offer.Create
                (
                    order,
                    request.providerId,
                    request.laborCost,
                    request.materialCost,
                    request.notes,
                    request.arrivalTime
                );



            await unitOfWork.Repository<Offer>().AddAsync(offer, cts);
            await unitOfWork.CompleteAsync(cts);

            return offer.Id;
        }
    }
}
