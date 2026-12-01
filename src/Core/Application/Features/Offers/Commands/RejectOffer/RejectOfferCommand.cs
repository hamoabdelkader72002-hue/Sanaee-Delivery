

using MediatR;

namespace Core.Application.Features.Offers.Commands.RejectOffer
{
    public sealed record RejectOfferCommand(int OfferId) : IRequest;
}
