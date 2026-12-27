using AutoMapper;
using AutoMapper.QueryableExtensions;
using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Offers.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Offers.Queries.GetAllOffersForOrder
{
    public sealed class GetAllOffersForOrderQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser) : IRequestHandler<GetAllOffersForOrderQuery, IReadOnlyList<GetAllOffersForOrderDto>>
    {
        public async Task<IReadOnlyList<GetAllOffersForOrderDto>> Handle(GetAllOffersForOrderQuery request, CancellationToken cts)
        {
            var order = await unitOfWork.Repository<Order>()
                .GetQueryableAsNoTracking()
                .Where(o => o.Id == request.OrderId)
                .Select(o => new
                {
                    o.UserId,
                    o.Status,
                    ProviderUserIds = o.Offers.Select(of => of.Provider.UserId).ToList()
                })
                .FirstOrDefaultAsync(cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), request.OrderId);

            var userId = currentUser.GetRequiredUserId();
            var isProvider = currentUser.IsInRole(nameof(UserType.Provider));

            if (!currentUser.IsInRole(nameof(UserType.Admin)) &&
                order.UserId != userId &&
                !order.ProviderUserIds.Contains(userId) &&
                !(isProvider && order.Status == OrderStatus.Pending))
                throw new NotFoundException(nameof(Order), request.OrderId);

            var offers = await unitOfWork.Repository<Offer>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()
                .Where(o => o.OrderId == request.OrderId)
                .ProjectTo<GetAllOffersForOrderDto>(mapper.ConfigurationProvider)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync(cts);

            // تحديث حالة العروض المنتهية للعرض فقط (دون تعديل قاعدة البيانات)
            var now = SystemClock.UtcNow;
            foreach (var offer in offers)
            {
                if (offer.Status == OfferStatus.Pending &&
                    offer.ExpiresAt is not null &&
                    offer.ExpiresAt <= now)
                {
                    offer.Status = OfferStatus.Expired;
                }
            }

            return offers;
        }
    }
}