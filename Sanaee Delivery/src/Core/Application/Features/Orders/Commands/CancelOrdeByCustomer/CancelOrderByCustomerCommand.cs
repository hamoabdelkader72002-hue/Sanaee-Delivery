using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Orders.Commands.CancelOrderByCustomer
{
    public sealed record CancelOrderByCustomerCommand(
        int OrderId,
        int ReasonId,
        string? Notes,
        int? ActorId = null,
        UserType? ActorRole = null) : IRequest;
}
