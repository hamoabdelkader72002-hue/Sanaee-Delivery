using Core.Domain.Time;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Application.Common.Contracts;

namespace Core.Application.Features.Offers.Commands.CreateOffer
{
    public sealed class CreateOfferCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser) : IRequestHandler<CreateOfferCommand, int>
    {
        public async Task<int> Handle(CreateOfferCommand request, CancellationToken cts)
        {
            var userId = currentUser.GetRequiredUserId();

            // المزوّد يُستخرج من المستخدم الحالي (لا من جسم الطلب)
            var provider = await unitOfWork.Repository<Provider>()
                .GetQueryableAsSplitQuery()
                .Include(x => x.ProviderDocuments)
                .Include(x => x.ProviderCategories)
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.UserId == userId, cts);

            if (provider is null)
                throw new ForbiddenAccessException("هذا الحساب ليس حساب مزوّد.");

            if (!provider.IsAvailable || !provider.Verified || !provider.User.IsActive)
                throw new ForbiddenAccessException("حساب المزوّد غير متاح أو غير موثّق حاليًا");

            var order = await unitOfWork.Repository<Order>().GetByIdAsync(request.dto.orderId, cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), request.dto.orderId);

            if (order.Status != OrderStatus.Pending)
                throw new BadRequestException("الطلب لم يعد متاحًا لتقديم عروض جديدة");

            if (!provider.ProviderCategories.Any(pc => pc.CategoryId == order.CategoryId))
                throw new BadRequestException("لا يمكنك تقديم عرض على طلب خارج نطاق تخصصاتك");

            if (!provider.HasApprovedWorkPermitFor(order.CategoryId))
            {
                throw new BadRequestException(
                    "لا يمكنك تقديم عرض على طلب في تصنيف يتطلب تصريح عمل معتمد غير متوفر في حسابك.",
                    "CATEGORY_WORK_PERMIT_REQUIRED");
            }

            var now = SystemClock.UtcNow;
            await unitOfWork.Repository<Offer>()
                .GetQueryable()
                .IgnoreQueryFilters()
                .Where(x =>
                    x.ProviderId == provider.ProviderId &&
                    x.OrderId == request.dto.orderId &&
                    x.Status == OfferStatus.Pending &&
                    x.ExpiresAt != null &&
                    x.ExpiresAt <= now)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, OfferStatus.Expired)
                    .SetProperty(x => x.UpdatedAt, now), cts);

            var hasActiveOffer = await unitOfWork.Repository<Offer>()
                .GetQueryable()
                .AnyAsync(x =>
                    x.ProviderId == provider.ProviderId &&
                    x.OrderId == request.dto.orderId &&
                    x.Status == OfferStatus.Pending, cts);

            if (hasActiveOffer)
                throw new BadRequestException("لديك عرض نشط بالفعل على هذا الطلب. انتظر انتهاءه أو قم بإلغائه.");

            var offer = Offer.Create(
                order,
                provider.ProviderId,
                request.dto.laborCost,
                request.dto.materialCost,
                request.dto.notes,
                request.dto.arrivalTime);

            await unitOfWork.Repository<Offer>().AddAsync(offer, cts);
            await unitOfWork.CompleteAsync(cts);

            return offer.Id;
        }
    }
}