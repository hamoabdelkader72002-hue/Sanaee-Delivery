

using AutoMapper;
using AutoMapper.QueryableExtensions;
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
    public sealed class GetAcceptedOfferQueryHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetAcceptedOfferQuery, GetOfferDto>
    {
        public async Task<GetOfferDto> Handle(GetAcceptedOfferQuery request, CancellationToken cts)
        {
            var acceptedOffer = await unitOfWork.Repository<Offer>()
                                                .GetQueryableAsNoTracking()
                                                .Where(o => o.OrderId == request.OrderId &&
                                                            o.Status == OfferStatus.Accepted)
                                                .ProjectTo<GetOfferDto>(mapper.ConfigurationProvider)
                                                .FirstOrDefaultAsync(cts);

            if (acceptedOffer is null)
                throw new NotFoundException(ErrorMessages.OrderNoAcceptedOffer);

            return acceptedOffer;
        }
    }
}
