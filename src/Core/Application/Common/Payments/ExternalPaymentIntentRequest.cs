using Core.Domain.Enums;

namespace Core.Application.Common.Payments
{
    public sealed record ExternalPaymentIntentRequest(
        int PaymentId,
        int UserId,
        int? OrderId,
        PaymentType Type,
        decimal Amount);
}
