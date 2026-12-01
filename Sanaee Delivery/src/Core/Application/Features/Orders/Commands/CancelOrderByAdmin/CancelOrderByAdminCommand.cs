using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Orders.Commands.CancelOrderByAdmin
{
    public sealed record CancelOrderByAdminCommand(
        int OrderId,
        int ReasonId,
        string? Notes,
        bool IssueRefund,
        int? AdminId = null,
        int? ActorId = null,
        UserType? ActorRole = null) : IRequest;
}
