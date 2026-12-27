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

namespace Core.Application.Features.Offers.Queries.GetOfferById
{
    public sealed class GetOfferByIdQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser) : IRequestHandler<GetOfferByIdQuery, GetOfferDto>
    {
        public async Task<GetOfferDto> Handle(GetOfferByIdQuery request, CancellationToken cts)
        {
            var info = await unitOfWork.Repository<Offer>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()
                .Where(o => o.Id == request.OfferId)
                .Select(o => new
                {
                    OrderUserId = o.Order.UserId,
                    ProviderUserId = o.Provider.UserId
                })
                .FirstOrDefaultAsync(cts);

            if (info is null)
                throw new NotFoundException(nameof(Offer), request.OfferId);

            var userId = currentUser.GetRequiredUserId();
            if (!currentUser.IsInRole(nameof(UserType.Admin)) &&
                info.OrderUserId != userId &&
                info.ProviderUserId != userId)
                throw new NotFoundException(nameof(Offer), request.OfferId);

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