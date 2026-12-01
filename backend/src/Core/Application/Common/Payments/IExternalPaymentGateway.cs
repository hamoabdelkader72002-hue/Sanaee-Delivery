using Core.Domain.Enums;

namespace Core.Application.Common.Payments
{
    /// <summary>
    /// واجهة مستقلة عن مزوّد الدفع. طبقة التطبيق لا تعرف Stripe مباشرة،
    /// بل تتعامل مع هذه الواجهة، ويوجد تنفيذها في طبقة الـ Infrastructure.
    /// </summary>
    public interface IExternalPaymentGateway
    {
        bool Supports(PaymentMethod method);

        Task<ExternalPaymentIntent> CreatePaymentIntentAsync(
            ExternalPaymentIntentRequest request,
            CancellationToken cts);

        Task<ExternalPaymentIntent> GetPaymentIntentAsync(
            string paymentIntentId,
            CancellationToken cts);

        Task<ExternalPaymentRefund> RefundAsync(
            string paymentIntentId,
            decimal amount,
            CancellationToken cts);

        /// <summary>
        /// يلغي PaymentIntent معلّقًا حتى لا يدفعه العميل بعد إغلاق الدفعة داخليًا.
        /// </summary>
        Task CancelPaymentIntentAsync(
            string paymentIntentId,
            CancellationToken cts);

        ExternalPaymentWebhookEvent ParseWebhook(string payload, string signature);
    }
}
