
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Orders.Commands.InProgressOrder
{
    public sealed record InProgressOrderCommand(
        int OrderId,
        int? ActorId = null,
        UserType? ActorRole = null) : IRequest;
}
