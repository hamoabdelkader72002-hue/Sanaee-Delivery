using MediatR;

namespace Core.Application.Features.Payments.Commands.RefundPayment
{
    public sealed record RefundPaymentCommand(
        int PaymentId,
        int? AdminId = null,
        bool ExternalRefundAlreadyCompleted = false,
        string? ExternalRefundId = null) : IRequest;
}
