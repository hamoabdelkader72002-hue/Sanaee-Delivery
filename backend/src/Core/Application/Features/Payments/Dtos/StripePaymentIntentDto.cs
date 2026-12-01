namespace Core.Application.Features.Payments.Dtos
{
    public sealed record StripePaymentIntentDto(
        int PaymentId,
        string PaymentIntentId,
        string ClientSecret,
        string PublishableKey,
        decimal Amount,
        string Currency);
}
