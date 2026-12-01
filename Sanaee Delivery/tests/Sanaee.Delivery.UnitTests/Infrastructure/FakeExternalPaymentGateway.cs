using Core.Application.Common.Payments;
using Core.Domain.Enums;

namespace Sanaee.Delivery.UnitTests.Infrastructure;

/// <summary>
/// بوابة دفع وهمية للاختبارات فقط. لا تتصل بـ Stripe ولا تحتاج مفاتيح حقيقية.
/// </summary>
internal sealed class FakeExternalPaymentGateway : IExternalPaymentGateway
{
    public int RefundCallCount { get; private set; }
    public int CancelCallCount { get; private set; }
    public string? LastPaymentIntentId { get; private set; }
    public decimal? LastAmount { get; private set; }
    public string RefundId { get; init; } = "re_test_123";

    public bool Supports(PaymentMethod method) => method == PaymentMethod.CreditCard;

    public Task<ExternalPaymentIntent> CreatePaymentIntentAsync(
        ExternalPaymentIntentRequest request,
        CancellationToken cts)
        => throw new NotSupportedException("الاختبار لا ينشئ PaymentIntent حقيقيًا.");

    public Task<ExternalPaymentIntent> GetPaymentIntentAsync(
        string paymentIntentId,
        CancellationToken cts)
        => throw new NotSupportedException("الاختبار لا يجلب PaymentIntent حقيقيًا.");

    public Task<ExternalPaymentRefund> RefundAsync(
        string paymentIntentId,
        decimal amount,
        CancellationToken cts)
    {
        RefundCallCount++;
        LastPaymentIntentId = paymentIntentId;
        LastAmount = amount;

        return Task.FromResult(new ExternalPaymentRefund(RefundId, "succeeded", amount));
    }

    public Task CancelPaymentIntentAsync(string paymentIntentId, CancellationToken cts)
    {
        CancelCallCount++;
        LastPaymentIntentId = paymentIntentId;
        return Task.CompletedTask;
    }

    public ExternalPaymentWebhookEvent ParseWebhook(string payload, string signature)
        => throw new NotSupportedException("الاختبار لا يحلل Webhook حقيقيًا.");
}
