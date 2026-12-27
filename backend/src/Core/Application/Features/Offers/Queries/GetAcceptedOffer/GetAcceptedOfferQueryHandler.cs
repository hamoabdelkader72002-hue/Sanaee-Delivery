using AutoMapper;
using AutoMapper.QueryableExtensions;
using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Offers.Dtos;
using Core.Application.Resources;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Offers.Queries.GetAcceptedOffer
{
    public sealed class GetAcceptedOfferQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser) : IRequestHandler<GetAcceptedOfferQuery, GetOfferDto>
    {
        public async Task<GetOfferDto> Handle(GetAcceptedOfferQuery request, CancellationToken cts)
        {
            var info = await unitOfWork.Repository<Offer>()
                .GetQueryableAsNoTracking()
                .Where(o => o.OrderId == request.OrderId && o.Status == OfferStatus.Accepted)
                .Select(o => new
                {
                    OrderUserId = o.Order.UserId,
                    ProviderUserId = o.Provider.UserId
                })
                .FirstOrDefaultAsync(cts);

            if (info is null)
                throw new NotFoundException(ErrorMessages.OrderNoAcceptedOffer);

            var userId = currentUser.GetRequiredUserId();
            if (!currentUser.IsInRole(nameof(UserType.Admin)) &&
                info.OrderUserId != userId &&
                info.ProviderUserId != userId)
                throw new NotFoundException(ErrorMessages.OrderNoAcceptedOffer);

            var acceptedOffer = await unitOfWork.Repository<Offer>()
                .GetQueryableAsNoTracking()
                .Where(o => o.OrderId == request.OrderId && o.Status == OfferStatus.Accepted)
                .ProjectTo<GetOfferDto>(mapper.ConfigurationProvider)
                .FirstOrDefaultAsync(cts);

            if (acceptedOffer is null)
                throw new NotFoundException(ErrorMessages.OrderNoAcceptedOffer);

            return acceptedOffer;
        }
    }
}