using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Payments;
using Core.Domain.Enums;
using Infrastructure.Persistence.Payments;

namespace Sanaee.Delivery.UnitTests.Payments;

public sealed class StripePaymentGatewayTests
{
    private const string WebhookSecret = "whsec_test_secret";
    private const string ApiVersion = "2025-12-15.clover";

    [Fact]
    public void ParseWebhook_WithValidSucceededEvent_ReturnsSucceededEvent()
    {
        var gateway = CreateGateway();
        var payload = CreateEventPayload(
            "evt_test_succeeded",
            "payment_intent.succeeded",
            new
            {
                id = "pi_test_succeeded",
                @object = "payment_intent",
                amount = 1000,
                amount_received = 1000,
                currency = "egp",
                status = "succeeded",
                metadata = new Dictionary<string, string> { ["paymentId"] = "1011" }
            });

        var result = gateway.ParseWebhook(payload, CreateSignature(payload, WebhookSecret));

        Assert.Equal(ExternalPaymentWebhookEventType.PaymentSucceeded, result.Type);
        Assert.Equal("pi_test_succeeded", result.PaymentIntentId);
        Assert.Equal(1011, result.PaymentId);
        Assert.Equal(10m, result.Amount);
        Assert.Equal("egp", result.Currency);
    }

    [Fact]
    public void ParseWebhook_WithCanceledEvent_ReturnsFailedEvent()
    {
        var gateway = CreateGateway();
        var payload = CreateEventPayload(
            "evt_test_canceled",
            "payment_intent.canceled",
            new
            {
                id = "pi_test_canceled",
                @object = "payment_intent",
                amount = 500,
                amount_received = 0,
                currency = "egp",
                status = "canceled",
                cancellation_reason = "requested_by_customer",
                metadata = new Dictionary<string, string> { ["paymentId"] = "1012" }
            });

        var result = gateway.ParseWebhook(payload, CreateSignature(payload, WebhookSecret));

        Assert.Equal(ExternalPaymentWebhookEventType.PaymentFailed, result.Type);
        Assert.Equal("pi_test_canceled", result.PaymentIntentId);
        Assert.Equal(1012, result.PaymentId);
        Assert.Equal(5m, result.Amount);
        Assert.Equal("requested_by_customer", result.FailureMessage);
    }

    [Fact]
    public void ParseWebhook_WithFullRefundEvent_ReturnsRefundedEvent()
    {
        var gateway = CreateGateway();
        var payload = CreateEventPayload(
            "evt_test_refunded",
            "charge.refunded",
            new
            {
                id = "ch_test_refunded",
                @object = "charge",
                amount = 1000,
                amount_refunded = 1000,
                currency = "egp",
                payment_intent = "pi_test_refunded",
                refunds = new
                {
                    @object = "list",
                    data = new[]
                    {
                        new
                        {
                            id = "re_test_123",
                            @object = "refund",
                            amount = 1000,
                            currency = "egp",
                            status = "succeeded"
                        }
                    }
                }
            });

        var result = gateway.ParseWebhook(payload, CreateSignature(payload, WebhookSecret));

        Assert.Equal(ExternalPaymentWebhookEventType.PaymentRefunded, result.Type);
        Assert.Equal("pi_test_refunded", result.PaymentIntentId);
        Assert.Equal(10m, result.Amount);
        Assert.Equal("re_test_123", result.ExternalRefundId);
    }

    [Fact]
    public void ParseWebhook_WithWrongCurrency_ReturnsIgnoredEvent()
    {
        var gateway = CreateGateway();
        var payload = CreateEventPayload(
            "evt_test_wrong_currency",
            "payment_intent.succeeded",
            new
            {
                id = "pi_test_wrong_currency",
                @object = "payment_intent",
                amount = 1000,
                amount_received = 1000,
                currency = "usd",
                status = "succeeded"
            });

        var result = gateway.ParseWebhook(payload, CreateSignature(payload, WebhookSecret));

        Assert.Equal(ExternalPaymentWebhookEventType.Ignored, result.Type);
        Assert.Null(result.PaymentIntentId);
    }

    [Fact]
    public void ParseWebhook_WithUnknownEvent_ReturnsIgnoredEvent()
    {
        var gateway = CreateGateway();
        var payload = CreateEventPayload(
            "evt_test_unknown",
            "customer.created",
            new
            {
                id = "cus_test_123",
                @object = "customer"
            });

        var result = gateway.ParseWebhook(payload, CreateSignature(payload, WebhookSecret));

        Assert.Equal(ExternalPaymentWebhookEventType.Ignored, result.Type);
    }

    [Fact]
    public void ParseWebhook_WithInvalidSignature_ThrowsBadRequest()
    {
        var gateway = CreateGateway();
        var payload = CreateEventPayload(
            "evt_test_invalid_signature",
            "payment_intent.succeeded",
            new
            {
                id = "pi_test_invalid",
                @object = "payment_intent",
                amount = 1000,
                amount_received = 1000,
                currency = "egp",
                status = "succeeded"
            });

        Assert.Throws<BadRequestException>(() =>
            gateway.ParseWebhook(payload, CreateSignature(payload, "whsec_wrong_secret")));
    }

    [Fact]
    public void ParseWebhook_WithoutSignature_ThrowsBadRequest()
    {
        var gateway = CreateGateway();

        Assert.Throws<BadRequestException>(() => gateway.ParseWebhook("{}", string.Empty));
    }

    [Fact]
    public void ParseWebhook_WithoutWebhookSecret_ThrowsBadRequest()
    {
        var gateway = new StripePaymentGateway(new StripeOptions
        {
            WebhookSecret = string.Empty,
            Currency = "egp",
            AmountMultiplier = 100
        });

        Assert.Throws<BadRequestException>(() =>
            gateway.ParseWebhook("{}", "t=123,v1=abc"));
    }

    [Fact]
    public async Task CreatePaymentIntent_WithoutSecretKey_ThrowsBadRequest()
    {
        var gateway = new StripePaymentGateway(new StripeOptions
        {
            SecretKey = string.Empty,
            Currency = "egp",
            AmountMultiplier = 100
        });

        await Assert.ThrowsAsync<BadRequestException>(() =>
            gateway.CreatePaymentIntentAsync(
                new ExternalPaymentIntentRequest(
                    PaymentId: 1011,
                    UserId: 2,
                    OrderId: null,
                    Type: PaymentType.WalletTopUp,
                    Amount: 10m),
                CancellationToken.None));
    }

    [Fact]
    public async Task Refund_WithoutSecretKey_ThrowsBadRequest()
    {
        var gateway = new StripePaymentGateway(new StripeOptions
        {
            SecretKey = string.Empty,
            Currency = "egp",
            AmountMultiplier = 100
        });

        await Assert.ThrowsAsync<BadRequestException>(() =>
            gateway.RefundAsync("pi_test_123", 10m, CancellationToken.None));
    }

    private static StripePaymentGateway CreateGateway()
        => new(new StripeOptions
        {
            WebhookSecret = WebhookSecret,
            Currency = "egp",
            AmountMultiplier = 100
        });

    private static string CreateEventPayload(string eventId, string eventType, object dataObject)
    {
        var payload = new Dictionary<string, object?>
        {
            ["id"] = eventId,
            ["object"] = "event",
            ["api_version"] = ApiVersion,
            ["created"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            ["livemode"] = false,
            ["pending_webhooks"] = 1,
            ["request"] = new Dictionary<string, object?>
            {
                ["id"] = null,
                ["idempotency_key"] = null
            },
            ["type"] = eventType,
            ["data"] = new Dictionary<string, object?>
            {
                ["object"] = dataObject
            }
        };

        return JsonSerializer.Serialize(payload);
    }

    private static string CreateSignature(string payload, string secret)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var signedPayload = $"{timestamp}.{payload}";
        var hash = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(secret),
            Encoding.UTF8.GetBytes(signedPayload));

        return $"t={timestamp},v1={Convert.ToHexString(hash).ToLowerInvariant()}";
    }
}
