using MediatR;

namespace Core.Application.Features.Payments.Commands.MarkPaymentAsFailed
{
    public sealed record MarkPaymentAsFailedCommand(
        int PaymentId,
        int? AdminId = null,
        bool IsSystemAction = false,
        bool ExternalCancellationConfirmed = false) : IRequest;
}
