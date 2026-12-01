using Core.Application.Common.Exceptions;
using Core.Application.Common.Payments;
using Stripe;

namespace Infrastructure.Persistence.Payments
{
    /// <summary>
    /// تنفيذ Stripe باستخدام PaymentIntent:
    /// - الـ Backend ينشئ PaymentIntent ويعيد clientSecret للعميل.
    /// - العميل يؤكد البطاقة باستخدام Stripe.js.
    /// - Stripe يرسل Webhook مؤكدًا للدفع، وهذا هو مصدر الحقيقة.
    /// </summary>
    public sealed class StripePaymentGateway : IExternalPaymentGateway
    {
        private readonly StripeOptions _options;
        private readonly StripeClient? _client;

        public StripePaymentGateway(StripeOptions options)
        {
            _options = options;
            _client = string.IsNullOrWhiteSpace(_options.SecretKey)
                ? null
                : new StripeClient(_options.SecretKey);
        }

        public bool Supports(Core.Domain.Enums.PaymentMethod method)
            => method == Core.Domain.Enums.PaymentMethod.CreditCard;

        public async Task<ExternalPaymentIntent> CreatePaymentIntentAsync(
            ExternalPaymentIntentRequest request,
            CancellationToken cts)
        {
            EnsureConfigured();

            var metadata = new Dictionary<string, string>
            {
                ["paymentId"] = request.PaymentId.ToString(),
                ["userId"] = request.UserId.ToString(),
                ["paymentType"] = request.Type.ToString()
            };

            if (request.OrderId is int orderId)
                metadata["orderId"] = orderId.ToString();

            var service = new PaymentIntentService(_client!);
            var intent = await service.CreateAsync(
                new PaymentIntentCreateOptions
                {
                    Amount = ToMinorUnits(request.Amount),
                    Currency = NormalizeCurrency(),
                    AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
                    {
                        Enabled = true
                    },
                    Metadata = metadata,
                    Description = $"Sanaee Delivery payment #{request.PaymentId}"
                },
                new RequestOptions
                {
                    // إعادة المحاولة لا تنشئ PaymentIntent جديدًا لنفس الدفعة الداخلية.
                    IdempotencyKey = $"payment-intent-{request.PaymentId}"
                },
                cts);

            return ToExternalIntent(intent);
        }

        public async Task<ExternalPaymentIntent> GetPaymentIntentAsync(
            string paymentIntentId,
            CancellationToken cts)
        {
            EnsureConfigured();

            var service = new PaymentIntentService(_client!);
            var intent = await service.GetAsync(paymentIntentId, null, null, cts);

            return ToExternalIntent(intent);
        }

        public async Task<ExternalPaymentRefund> RefundAsync(
            string paymentIntentId,
            decimal amount,
            CancellationToken cts)
        {
            EnsureConfigured();

            var service = new RefundService(_client!);
            var refund = await service.CreateAsync(
                new RefundCreateOptions
                {
                    PaymentIntent = paymentIntentId,
                    Amount = ToMinorUnits(amount),
                    Reason = "requested_by_customer"
                },
                new RequestOptions
                {
                    // نفس الدفعة لا تُسترد مرتين حتى لو أعاد العميل المحاولة.
                    IdempotencyKey = $"refund-{paymentIntentId}"
                },
                cts);

            return new ExternalPaymentRefund(
                refund.Id,
                refund.Status ?? string.Empty,
                FromMinorUnits(refund.Amount));
        }

        public async Task CancelPaymentIntentAsync(
            string paymentIntentId,
            CancellationToken cts)
        {
            EnsureConfigured();

            var service = new PaymentIntentService(_client!);
            await service.CancelAsync(paymentIntentId, cancellationToken: cts);
        }

        public ExternalPaymentWebhookEvent ParseWebhook(string payload, string signature)
        {
            if (string.IsNullOrWhiteSpace(_options.WebhookSecret))
                throw new BadRequestException("Stripe Webhook Secret غير مهيأ في إعدادات الخادم.");

            if (string.IsNullOrWhiteSpace(signature))
                throw new BadRequestException("ترويسة Stripe-Signature مطلوبة.");

            try
            {
                // Stripe يوقّع جسم الطلب الأصلي. أي تعديل على JSON يفسد التوقيع.
                var stripeEvent = EventUtility.ConstructEvent(
                    payload,
                    signature,
                    _options.WebhookSecret,
                    tolerance: 300,
                    throwOnApiVersionMismatch: false);

                return stripeEvent.Type switch
                {
                    "payment_intent.succeeded" => MapPaymentIntentSucceeded(stripeEvent),
                    "payment_intent.canceled" => MapPaymentIntentCanceled(stripeEvent),
                    "charge.refunded" => MapChargeRefunded(stripeEvent),
                    _ => new ExternalPaymentWebhookEvent(
                        stripeEvent.Id,
                        ExternalPaymentWebhookEventType.Ignored,
                        null,
                        null,
                        null,
                        null,
                        null,
                        null)
                };
            }
            catch (StripeException ex)
            {
                throw new BadRequestException("توقيع Stripe غير صالح.", ex);
            }
            catch (ArgumentException ex)
            {
                throw new BadRequestException("حمولة Stripe غير صالحة.", ex);
            }
        }

        private ExternalPaymentWebhookEvent MapPaymentIntentSucceeded(Event stripeEvent)
        {
            var intent = stripeEvent.Data.Object as PaymentIntent;

            if (intent is null || !IsExpectedCurrency(intent.Currency))
                return Ignored(stripeEvent.Id);

            return new ExternalPaymentWebhookEvent(
                stripeEvent.Id,
                ExternalPaymentWebhookEventType.PaymentSucceeded,
                intent.Id,
                GetPaymentId(intent.Metadata),
                FromMinorUnits(intent.AmountReceived),
                intent.Currency,
                null,
                null);
        }

        private ExternalPaymentWebhookEvent MapPaymentIntentCanceled(Event stripeEvent)
        {
            var intent = stripeEvent.Data.Object as PaymentIntent;

            if (intent is null || !IsExpectedCurrency(intent.Currency))
                return Ignored(stripeEvent.Id);

            return new ExternalPaymentWebhookEvent(
                stripeEvent.Id,
                ExternalPaymentWebhookEventType.PaymentFailed,
                intent.Id,
                GetPaymentId(intent.Metadata),
                FromMinorUnits(intent.Amount),
                intent.Currency,
                null,
                intent.CancellationReason);
        }

        private ExternalPaymentWebhookEvent MapChargeRefunded(Event stripeEvent)
        {
            var charge = stripeEvent.Data.Object as Charge;

            if (charge is null ||
                string.IsNullOrWhiteSpace(charge.PaymentIntentId) ||
                !IsExpectedCurrency(charge.Currency))
                return Ignored(stripeEvent.Id);

            var refund = charge.Refunds?.Data?.FirstOrDefault();

            return new ExternalPaymentWebhookEvent(
                stripeEvent.Id,
                ExternalPaymentWebhookEventType.PaymentRefunded,
                charge.PaymentIntentId,
                null,
                FromMinorUnits(charge.AmountRefunded),
                charge.Currency,
                refund?.Id,
                null);
        }

        private ExternalPaymentIntent ToExternalIntent(PaymentIntent intent)
        {
            if (string.IsNullOrWhiteSpace(intent.ClientSecret))
                throw new BadRequestException("Stripe لم يُرجع client secret لهذه العملية.");

            return new ExternalPaymentIntent(
                intent.Id,
                intent.ClientSecret,
                _options.PublishableKey,
                intent.Currency,
                FromMinorUnits(intent.Amount));
        }

        private void EnsureConfigured()
        {
            if (_client is null)
                throw new BadRequestException(
                    "Stripe غير مهيأ. أضف Stripe:SecretKey في إعدادات الخادم.");
        }

        private long ToMinorUnits(decimal amount)
            => checked((long)Math.Round(
                amount * NormalizeMultiplier(),
                MidpointRounding.AwayFromZero));

        private decimal FromMinorUnits(long amount)
            => amount / (decimal)NormalizeMultiplier();

        private int NormalizeMultiplier()
            => _options.AmountMultiplier > 0 ? _options.AmountMultiplier : 100;

        private string NormalizeCurrency()
            => string.IsNullOrWhiteSpace(_options.Currency)
                ? "egp"
                : _options.Currency.Trim().ToLowerInvariant();

        private bool IsExpectedCurrency(string? currency)
            => string.Equals(
                currency,
                NormalizeCurrency(),
                StringComparison.OrdinalIgnoreCase);

        private static int? GetPaymentId(IReadOnlyDictionary<string, string>? metadata)
        {
            if (metadata is not null &&
                metadata.TryGetValue("paymentId", out var raw) &&
                int.TryParse(raw, out var paymentId))
                return paymentId;

            return null;
        }

        private static ExternalPaymentWebhookEvent Ignored(string eventId)
            => new(
                eventId,
                ExternalPaymentWebhookEventType.Ignored,
                null,
                null,
                null,
                null,
                null,
                null);
    }
}
