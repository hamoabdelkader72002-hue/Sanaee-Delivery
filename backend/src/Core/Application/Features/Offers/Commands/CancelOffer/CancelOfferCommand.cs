

using MediatR;

namespace Core.Application.Features.Offers.Commands.CancelOffer
{
    public sealed record CancelOfferCommand(int OfferId) : IRequest;
}
