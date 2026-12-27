using Core.Application.Features.Offers.Dtos;
using MediatR;

namespace Core.Application.Features.Offers.Commands.CreateOffer
{
    public sealed record CreateOfferCommand(CreateOfferDto dto) : IRequest<int>;
}