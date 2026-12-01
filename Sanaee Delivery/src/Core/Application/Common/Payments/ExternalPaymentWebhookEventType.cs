namespace Core.Application.Common.Payments
{
    public enum ExternalPaymentWebhookEventType
    {
        Ignored = 0,
        PaymentSucceeded = 1,
        PaymentFailed = 2,
        PaymentRefunded = 3
    }
}
