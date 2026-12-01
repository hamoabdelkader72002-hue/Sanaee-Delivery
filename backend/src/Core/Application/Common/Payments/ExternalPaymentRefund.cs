namespace Core.Application.Common.Payments
{
    public sealed record ExternalPaymentRefund(
        string RefundId,
        string Status,
        decimal Amount);
}
