using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Payments;
using Core.Application.Common.Services;
using Core.Application.Features.Payments.Commands.HandleExternalPaymentWebhook;
using Core.Application.Features.Payments.Commands.MarkPaymentAsFailed;
using Core.Application.Features.Payments.Commands.MarkPaymentAsSuccess;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Payments;

public sealed class HandleExternalPaymentWebhookTests
{
    [Fact]
    public async Task Handle_WithIgnoredEvent_DoesNotSendAnyCommand()
    {
        var sender = new Mock<ISender>();
        var unitOfWork = CreateUnitOfWork([]);
        var handler = CreateHandler(unitOfWork, sender);

        await handler.Handle(
            new HandleExternalPaymentWebhookCommand(new ExternalPaymentWebhookEvent(
                "evt_ignored",
                ExternalPaymentWebhookEventType.Ignored,
                null,
                null,
                null,
                null,
                null,
                null)),
            CancellationToken.None);

        sender.VerifyNoOtherCalls();
        unitOfWork.Verify(u => u.Repository<Payment>(), Times.Never);
    }

    [Fact]
    public async Task Handle_WithSucceededEventForPendingPayment_SendsSuccessCommand()
    {
        var payment = CreatePendingPayment(1011, "pi_test_1011");
        var sender = new Mock<ISender>();
        var unitOfWork = CreateUnitOfWork([payment]);
        var handler = CreateHandler(unitOfWork, sender);

        await handler.Handle(
            new HandleExternalPaymentWebhookCommand(CreateEvent(
                ExternalPaymentWebhookEventType.PaymentSucceeded,
                "pi_test_1011",
                1011,
                10m)),
            CancellationToken.None);

        sender.Verify(s => s.Send(
            It.Is<MarkPaymentAsSuccessCommand>(c =>
                c.PaymentId == 1011 &&
                c.TransactionReference == "pi_test_1011"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WithSucceededEventForSuccessfulPayment_DoesNotSendCommand()
    {
        var payment = CreatePendingPayment(1011, "pi_test_1011");
        payment.MarkAsSuccess("pi_test_1011");
        var sender = new Mock<ISender>();
        var unitOfWork = CreateUnitOfWork([payment]);
        var handler = CreateHandler(unitOfWork, sender);

        await handler.Handle(
            new HandleExternalPaymentWebhookCommand(CreateEvent(
                ExternalPaymentWebhookEventType.PaymentSucceeded,
                "pi_test_1011",
                1011,
                10m)),
            CancellationToken.None);

        sender.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_WithSucceededEventAndWrongAmount_DoesNotSendCommand()
    {
        var payment = CreatePendingPayment(1011, "pi_test_1011");
        var sender = new Mock<ISender>();
        var unitOfWork = CreateUnitOfWork([payment]);
        var handler = CreateHandler(unitOfWork, sender);

        await handler.Handle(
            new HandleExternalPaymentWebhookCommand(CreateEvent(
                ExternalPaymentWebhookEventType.PaymentSucceeded,
                "pi_test_1011",
                1011,
                5m)),
            CancellationToken.None);

        sender.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_WithCanceledEventForPendingPayment_SendsFailedCommand()
    {
        var payment = CreatePendingPayment(1012, "pi_test_1012");
        var sender = new Mock<ISender>();
        var unitOfWork = CreateUnitOfWork([payment]);
        var handler = CreateHandler(unitOfWork, sender);

        await handler.Handle(
            new HandleExternalPaymentWebhookCommand(CreateEvent(
                ExternalPaymentWebhookEventType.PaymentFailed,
                "pi_test_1012",
                1012,
                5m)),
            CancellationToken.None);

        sender.Verify(s => s.Send(
            It.Is<MarkPaymentAsFailedCommand>(c => c.PaymentId == 1012),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WithUnknownPayment_DoesNotSendCommand()
    {
        var sender = new Mock<ISender>();
        var unitOfWork = CreateUnitOfWork([]);
        var handler = CreateHandler(unitOfWork, sender);

        await handler.Handle(
            new HandleExternalPaymentWebhookCommand(CreateEvent(
                ExternalPaymentWebhookEventType.PaymentSucceeded,
                "pi_test_missing",
                9999,
                10m)),
            CancellationToken.None);

        sender.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_WithMismatchedExternalId_DoesNotSendCommand()
    {
        var payment = CreatePendingPayment(1011, "pi_test_1011");
        var sender = new Mock<ISender>();
        var unitOfWork = CreateUnitOfWork([payment]);
        var handler = CreateHandler(unitOfWork, sender);

        await handler.Handle(
            new HandleExternalPaymentWebhookCommand(CreateEvent(
                ExternalPaymentWebhookEventType.PaymentSucceeded,
                "pi_test_other",
                1011,
                10m)),
            CancellationToken.None);

        sender.VerifyNoOtherCalls();
    }

    private static HandleExternalPaymentWebhookCommandHandler CreateHandler(
        Mock<IUnitOfWork> unitOfWork,
        Mock<ISender> sender)
        => new(unitOfWork.Object, sender.Object, null!);

    private static Mock<IUnitOfWork> CreateUnitOfWork(IReadOnlyList<Payment> payments)
    {
        var repository = new Mock<IBaseRepository<Payment>>();
        repository.Setup(r => r.GetQueryable()).Returns(payments.AsAsyncQueryable());
        repository.Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) =>
                payments.FirstOrDefault(p => p.PaymentId == id));

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.Repository<Payment>()).Returns(repository.Object);
        unitOfWork.Setup(u => u.CompleteAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        return unitOfWork;
    }

    private static ExternalPaymentWebhookEvent CreateEvent(
        ExternalPaymentWebhookEventType type,
        string paymentIntentId,
        int paymentId,
        decimal amount)
        => new(
            $"evt_test_{paymentIntentId}",
            type,
            paymentIntentId,
            paymentId,
            amount,
            "egp",
            null,
            null);

    private static Payment CreatePendingPayment(int paymentId, string externalPaymentId)
    {
        var payment = new Payment(
            amount: 10m,
            method: PaymentMethod.CreditCard,
            type: PaymentType.WalletTopUp,
            userId: 2,
            orderId: null,
            idempotencyKey: $"test-{paymentId}");

        SetPaymentId(payment, paymentId);
        payment.AttachExternalPayment(externalPaymentId);
        return payment;
    }

    private static void SetPaymentId(Payment payment, int paymentId)
    {
        var property = typeof(Payment).GetProperty(nameof(Payment.PaymentId))!;
        property.GetSetMethod(nonPublic: true)!.Invoke(payment, [paymentId]);
    }
}
