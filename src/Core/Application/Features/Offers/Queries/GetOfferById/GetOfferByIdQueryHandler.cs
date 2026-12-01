using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Offers.Dtos;
using Core.Application.Features.Offers.Queries.GetOfferById;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Offers.Queries.GetOfferById
{
    public sealed class GetOfferByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetOfferByIdQuery, GetOfferDto>
    {
        public async Task<GetOfferDto> Handle(GetOfferByIdQuery request, CancellationToken cts)
        {
            // نتجاوز الفلتر العام حتى يظهر العرض حتى لو انتهت صلاحيته، مع تصحيح حالته للعرض.
            var offer = await unitOfWork.Repository<Offer>()
                                      .GetQueryableAsNoTracking()
                                      .IgnoreQueryFilters()
                                      .Where(o => o.Id == request.OfferId)
                                      .ProjectTo<GetOfferDto>(mapper.ConfigurationProvider)
                                      .FirstOrDefaultAsync(cts);

            if (offer is null)
                throw new NotFoundException(nameof(Offer), request.OfferId);

            if (offer.Status == OfferStatus.Pending &&
                offer.ExpiresAt is not null &&
                offer.ExpiresAt <= SystemClock.UtcNow)
            {
                offer.Status = OfferStatus.Expired;
            }

            return offer;
        }
    }
}