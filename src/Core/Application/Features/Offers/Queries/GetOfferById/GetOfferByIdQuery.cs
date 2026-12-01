
using Core.Application.Features.Offers.Dtos;
using MediatR;

namespace Core.Application.Features.Offers.Queries.GetOfferById
{
    public sealed record GetOfferByIdQuery(int OfferId) : IRequest<GetOfferDto>;
}
