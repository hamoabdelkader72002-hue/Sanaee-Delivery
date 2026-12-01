using Core.Application.Common.Services;
using Core.Application.Features.Payments.Commands.CreatePayment;
using Core.Application.Features.Payments.Commands.MarkPaymentAsSuccess;
using Core.Application.Features.Payments.Commands.RefundPayment;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Concurrency;

/// <summary>
/// اختبارات تزامن حقيقية: أكثر من DbContext/UnitOfWork على نفس قاعدة SQLite.
/// يستخدم SqliteRowVersionInterceptor لمحاكاة rowversion في SQL Server،
/// لذلك تُكشف التعارضات بدل الكتابة فوق بيانات عملية أخرى.
/// </summary>
public sealed class PaymentAndRefundConcurrencyTests
{
    [Fact]
    public async Task ConcurrentPaymentConfirmation_CreditsWalletOnce()
    {
        await using var database = await SharedTestDatabase.CreateAsync();

        int paymentId;
        int customerId;

        await using (var seed = database.CreateScope())
        {
            var customer = await TestDataSeeder.AddCustomerAsync(seed.Context);
            customerId = customer.UserId;

            var payment = new Payment(
                amount: 250m,
                method: PaymentMethod.CreditCard,
                type: PaymentType.WalletTopUp,
                userId: customer.UserId);

            seed.Context.Payments.Add(payment);
            await seed.Context.SaveChangesAsync();

            paymentId = payment.PaymentId;
        }

        await using var firstScope = database.CreateScope();
        await using var secondScope = database.CreateScope();

        var firstHandler = new MarkPaymentAsSuccessCommandHandler(
            firstScope.UnitOfWork,
            new OrderSettlementService(firstScope.UnitOfWork));

        var secondHandler = new MarkPaymentAsSuccessCommandHandler(
            secondScope.UnitOfWork,
            new OrderSettlementService(secondScope.UnitOfWork));

        await Task.WhenAll(
            Task.Run(() => firstHandler.Handle(
                new MarkPaymentAsSuccessCommand(paymentId, "pi_concurrent_topup"),
                CancellationToken.None)),
            Task.Run(() => secondHandler.Handle(
                new MarkPaymentAsSuccessCommand(paymentId, "pi_concurrent_topup"),
                CancellationToken.None)));

        await using var verify = database.CreateScope();

        var paymentAfter = await verify.Context.Payments
            .AsNoTracking()
            .SingleAsync(p => p.PaymentId == paymentId);
        var wallet = await verify.Context.Wallets
            .AsNoTracking()
            .SingleAsync(w => w.UserId == customerId);

        Assert.Equal(PaymentStatus.Success, paymentAfter.Status);
        Assert.Equal(250m, wallet.Balance);

        Assert.Equal(
            1,
            await verify.Context.WalletTransactions.CountAsync(t =>
                t.WalletId == wallet.WalletId &&
                t.Type == TransactionType.Deposit));

        Assert.Equal(
            1,
            await verify.Context.AuditLogs.CountAsync(a =>
                a.EntityId == paymentId &&
                a.EntityName == EntityName.Payment &&
                a.Action == ActionType.PaymentConfirmed));
    }

    [Fact]
    public async Task ConcurrentRefund_ReversesWalletAndSettlementOnce()
    {
        await using var database = await SharedTestDatabase.CreateAsync();

        int paymentId;
        int customerId;
        int providerUserId;
        int orderId;

        await using (var seed = database.CreateScope())
        {
            var category = await TestDataSeeder.AddCategoryAsync(seed.Context);
            var customer = await TestDataSeeder.AddCustomerAsync(
                seed.Context,
                walletBalance: 200m);
            var (_, provider) = await TestDataSeeder.AddVerifiedProviderAsync(
                seed.Context,
                category.CategoryId);
            var address = await TestDataSeeder.AddAddressAsync(
                seed.Context,
                customer.UserId);
            var (order, _) = await TestDataSeeder.AddAcceptedOrderAsync(
                seed.Context,
                customer,
                provider.ProviderId,
                category,
                address,
                laborCost: 100m);

            customerId = customer.UserId;
            providerUserId = provider.UserId;
            orderId = order.Id;

            var settlement = new OrderSettlementService(seed.UnitOfWork);
            var createPayment = new CreatePaymentCommandHandler(
                seed.UnitOfWork,
                settlement,
                new FakeNotificationService());

            paymentId = await createPayment.Handle(
                new CreatePaymentCommand(
                    100m,
                    PaymentMethod.Wallet,
                    PaymentType.OrderPayment,
                    customer.UserId,
                    order.Id),
                CancellationToken.None);
        }

        await using var firstScope = database.CreateScope();
        await using var secondScope = database.CreateScope();

        var firstHandler = CreateRefundHandler(firstScope);
        var secondHandler = CreateRefundHandler(secondScope);

        await Task.WhenAll(
            Task.Run(() => firstHandler.Handle(
                new RefundPaymentCommand(paymentId),
                CancellationToken.None)),
            Task.Run(() => secondHandler.Handle(
                new RefundPaymentCommand(paymentId),
                CancellationToken.None)));

        await using var verify = database.CreateScope();

        var payment = await verify.Context.Payments
            .AsNoTracking()
            .SingleAsync(p => p.PaymentId == paymentId);
        var customerWallet = await verify.Context.Wallets
            .AsNoTracking()
            .SingleAsync(w => w.UserId == customerId);
        var providerWallet = await verify.Context.Wallets
            .AsNoTracking()
            .SingleAsync(w => w.UserId == providerUserId);

        Assert.Equal(PaymentStatus.Refunded, payment.Status);
        Assert.Equal(200m, customerWallet.Balance);
        Assert.Equal(0m, providerWallet.Balance);

        Assert.Equal(
            1,
            await verify.Context.WalletTransactions.CountAsync(t =>
                t.WalletId == customerWallet.WalletId &&
                t.Type == TransactionType.Refund &&
                t.OrderId == orderId));

        Assert.Equal(
            1,
            await verify.Context.WalletTransactions.CountAsync(t =>
                t.WalletId == providerWallet.WalletId &&
                t.Type == TransactionType.OrderEarningReversal &&
                t.OrderId == orderId));

        Assert.Equal(
            1,
            await verify.Context.AuditLogs.CountAsync(a =>
                a.EntityId == paymentId &&
                a.EntityName == EntityName.Payment &&
                a.Action == ActionType.PaymentRefunded));
    }

    [Fact]
    public async Task ConcurrentPaymentCreation_WithSameIdempotencyKey_CreatesOnePayment()
    {
        await using var database = await SharedTestDatabase.CreateAsync();

        int customerId;
        int providerUserId;
        int orderId;

        await using (var seed = database.CreateScope())
        {
            var category = await TestDataSeeder.AddCategoryAsync(seed.Context);
            var customer = await TestDataSeeder.AddCustomerAsync(
                seed.Context,
                walletBalance: 200m);
            var (_, provider) = await TestDataSeeder.AddVerifiedProviderAsync(
                seed.Context,
                category.CategoryId);
            var address = await TestDataSeeder.AddAddressAsync(
                seed.Context,
                customer.UserId);
            var (order, _) = await TestDataSeeder.AddAcceptedOrderAsync(
                seed.Context,
                customer,
                provider.ProviderId,
                category,
                address,
                laborCost: 100m);

            customerId = customer.UserId;
            providerUserId = provider.UserId;
            orderId = order.Id;
        }

        var command = new CreatePaymentCommand(
            100m,
            PaymentMethod.Wallet,
            PaymentType.OrderPayment,
            customerId,
            orderId,
            IdempotencyKey: "same-key-concurrent");

        await using var firstScope = database.CreateScope();
        await using var secondScope = database.CreateScope();

        var firstHandler = new CreatePaymentCommandHandler(
            firstScope.UnitOfWork,
            new OrderSettlementService(firstScope.UnitOfWork),
            new FakeNotificationService());

        var secondHandler = new CreatePaymentCommandHandler(
            secondScope.UnitOfWork,
            new OrderSettlementService(secondScope.UnitOfWork),
            new FakeNotificationService());

        var results = await Task.WhenAll(
            Task.Run(() => firstHandler.Handle(command, CancellationToken.None)),
            Task.Run(() => secondHandler.Handle(command, CancellationToken.None)));

        await using var verify = database.CreateScope();

        var payments = await verify.Context.Payments
            .AsNoTracking()
            .Where(p => p.OrderId == orderId)
            .ToListAsync();
        var customerWallet = await verify.Context.Wallets
            .AsNoTracking()
            .SingleAsync(w => w.UserId == customerId);
        var providerWallet = await verify.Context.Wallets
            .AsNoTracking()
            .SingleAsync(w => w.UserId == providerUserId);

        Assert.Single(payments);
        Assert.Equal(payments[0].PaymentId, results[0]);
        Assert.Equal(payments[0].PaymentId, results[1]);
        Assert.Equal(100m, customerWallet.Balance);
        Assert.Equal(90m, providerWallet.Balance);
    }

    private static RefundPaymentCommandHandler CreateRefundHandler(TestDatabaseScope scope)
    {
        var settlement = new OrderSettlementService(scope.UnitOfWork);
        var refundService = new OrderRefundService(
            scope.UnitOfWork,
            settlement,
            new FakeExternalPaymentGateway());

        return new RefundPaymentCommandHandler(scope.UnitOfWork, refundService);
    }
}
