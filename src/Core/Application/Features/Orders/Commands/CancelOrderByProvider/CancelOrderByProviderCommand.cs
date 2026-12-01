using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Orders.Commands.CancelOrderByProvider
{
    public sealed record CancelOrderByProviderCommand(
        int OrderId,
        int ReasonId,
        string? Notes,
        int? ActorId = null,
        UserType? ActorRole = null) : IRequest;
}
