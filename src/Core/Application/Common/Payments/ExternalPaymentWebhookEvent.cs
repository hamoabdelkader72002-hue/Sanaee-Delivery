namespace Core.Application.Common.Payments
{
    /// <summary>
    /// تمثيل مبسّط لحدث الـ Webhook بعد التحقق من توقيعه،
    /// حتى لا تعتمد طبقة التطبيق على أنواع Stripe نفسها.
    /// </summary>
    public sealed record ExternalPaymentWebhookEvent(
        string EventId,
        ExternalPaymentWebhookEventType Type,
        string? PaymentIntentId,
        int? PaymentId,
        decimal? Amount,
        string? Currency,
        string? ExternalRefundId,
        string? FailureMessage);
}
