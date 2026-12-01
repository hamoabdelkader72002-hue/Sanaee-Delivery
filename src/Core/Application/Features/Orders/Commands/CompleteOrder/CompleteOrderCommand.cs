
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Orders.Commands.CompleteOrder
{
    public sealed record CompleteOrderCommand(
        int OrderId,
        int? ActorId = null,
        UserType? ActorRole = null) : IRequest;
}
