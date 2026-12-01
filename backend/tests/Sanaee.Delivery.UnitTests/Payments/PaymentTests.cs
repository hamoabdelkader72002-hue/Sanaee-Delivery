using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Exceptions;

namespace Sanaee.Delivery.UnitTests.Payments;

public sealed class PaymentTests
{
    [Fact]
    public void AttachExternalPayment_WhenPending_StoresStripeReference()
    {
        var payment = CreatePendingPayment();

        payment.AttachExternalPayment("pi_test_123");

        Assert.Equal("pi_test_123", payment.ExternalPaymentId);
    }

    [Fact]
    public void AttachExternalPayment_WhenAlreadySuccessful_Throws()
    {
        var payment = CreatePendingPayment();
        payment.MarkAsSuccess("pi_test_123");

        Assert.Throws<DomainException>(() =>
            payment.AttachExternalPayment("pi_test_456"));
    }

    [Fact]
    public void AttachExternalPayment_WithDifferentReference_Throws()
    {
        var payment = CreatePendingPayment();
        payment.AttachExternalPayment("pi_test_123");

        Assert.Throws<DomainException>(() =>
            payment.AttachExternalPayment("pi_test_456"));
    }

    [Fact]
    public void MarkAsSuccess_WhenAlreadySuccessful_DoesNotChangeReference()
    {
        var payment = CreatePendingPayment();
        payment.MarkAsSuccess("pi_test_first");

        payment.MarkAsSuccess("pi_test_second");

        Assert.Equal(PaymentStatus.Success, payment.Status);
        Assert.Equal("pi_test_first", payment.TransactionReference);
    }

    [Fact]
    public void Refund_WhenSuccessful_SetsRefundedStatusAndReference()
    {
        var payment = CreatePendingPayment();
        payment.MarkAsSuccess("pi_test_123");

        payment.Refund("re_test_123");

        Assert.Equal(PaymentStatus.Refunded, payment.Status);
        Assert.Equal("re_test_123", payment.ExternalRefundId);
        Assert.NotNull(payment.RefundedAt);
    }

    [Fact]
    public void Refund_WhenPending_Throws()
    {
        var payment = CreatePendingPayment();

        Assert.Throws<DomainException>(() => payment.Refund());
    }

    [Fact]
    public void MarkAsFailed_WhenSuccessful_Throws()
    {
        var payment = CreatePendingPayment();
        payment.MarkAsSuccess("pi_test_123");

        Assert.Throws<DomainException>(payment.MarkAsFailed);
    }

    private static Payment CreatePendingPayment()
        => new(
            amount: 10m,
            method: PaymentMethod.CreditCard,
            type: PaymentType.WalletTopUp,
            userId: 2,
            orderId: null,
            idempotencyKey: "test-key");
}
