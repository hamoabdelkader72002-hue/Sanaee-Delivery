

using MediatR;

namespace Core.Application.Features.CancellationReasons.Commands.ActivateCancelationReason
{
    public sealed record ActivateCancelationReasonCommand(int ReasonId) : IRequest;
}
