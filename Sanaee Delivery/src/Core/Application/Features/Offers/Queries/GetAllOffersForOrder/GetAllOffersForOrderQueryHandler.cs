using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.Offers.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Offers.Queries.GetAllOffersForOrder
{
    public sealed class GetAllOffersForOrderQueryHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetAllOffersForOrderQuery, IReadOnlyList<GetAllOffersForOrderDto>>
    {
        public async Task<IReadOnlyList<GetAllOffersForOrderDto>> Handle(GetAllOffersForOrderQuery request, CancellationToken cts)
        {
            // نعرض كل عروض الطلب الحقيقية بما فيها العروض التي انتهت صلاحيتها،
            // لأن الفلتر العام على العرض كان يخفي العرض المنتهي تمامًا فيظهر للعميل
            // أن "لا توجد عروض" رغم وجودها في قاعدة البيانات.
            var offers = await unitOfWork.Repository<Offer>()
                                         .GetQueryableAsNoTracking()
                                         .IgnoreQueryFilters()
                                         .Where(o => o.OrderId == request.OrderId)
                                         .ProjectTo<GetAllOffersForOrderDto>(mapper.ConfigurationProvider)
                                         .OrderByDescending(o => o.CreatedAt)
                                         .ToListAsync(cts);

            // تصحيح حالة العرض المنتهي في الذاكرة دون تعديل قاعدة البيانات.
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