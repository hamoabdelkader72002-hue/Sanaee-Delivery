using MediatR;

namespace Core.Application.Features.Payments.Commands.MarkPaymentAsSuccess
{
    public sealed record MarkPaymentAsSuccessCommand(
        int PaymentId,
        string TransactionReference,
        int? AdminId = null,
        bool IsSystemAction = false,
        bool AllowFailedRecovery = false) : IRequest;
}
