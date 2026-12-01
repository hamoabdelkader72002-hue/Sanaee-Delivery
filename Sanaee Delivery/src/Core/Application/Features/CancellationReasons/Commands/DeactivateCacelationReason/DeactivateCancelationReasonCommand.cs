using MediatR;

namespace Core.Application.Features.CancellationReasons.Commands.DeactivateCacelationReason
{
    public sealed record DeactivateCancelationReasonCommand(int ReasonId) : IRequest;
}
