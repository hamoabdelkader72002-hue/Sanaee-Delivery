

using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.CancellationReasons.Commands.UpdateCancelationReason
{
    public sealed record UpdateCancelationReasonCommand(int ReasonId, string? Text, UserType? ApplicableTo)
        : IRequest;
}
