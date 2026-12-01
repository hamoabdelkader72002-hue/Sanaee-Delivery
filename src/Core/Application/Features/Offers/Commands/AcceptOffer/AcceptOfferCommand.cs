

using MediatR;

namespace Core.Application.Features.Offers.Commands.AcceptOffer
{
    public sealed record AcceptOfferCommand(int OfferId) : IRequest;
}
