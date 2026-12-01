namespace Core.Application.Common.Payments
{
    public sealed record ExternalPaymentIntent(
        string PaymentIntentId,
        string ClientSecret,
        string PublishableKey,
        string Currency,
        decimal Amount);
}
