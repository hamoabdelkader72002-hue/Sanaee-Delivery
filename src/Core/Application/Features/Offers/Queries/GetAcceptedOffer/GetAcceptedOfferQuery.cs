

using Core.Application.Features.Offers.Dtos;
using MediatR;

namespace Core.Application.Features.Offers.Queries.GetAcceptedOffer
{
    public sealed record GetAcceptedOfferQuery(int OrderId) : IRequest<GetOfferDto>;
}
