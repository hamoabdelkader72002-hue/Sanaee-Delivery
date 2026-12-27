using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Application.Features.Payments.Commands.CreatePaymentComplaint;
using Core.Application.Features.Payments.Commands.MarkPaymentAsSuccess;
using Core.Application.Features.Payments.Commands.RefundPayment;
using Core.Application.Features.Payments.Commands.ResolvePaymentComplaint;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Payments;

/// <summary>
/// اختبارات تكامل على قاعدة SQLite داخلية. الهدف هو اختبار حفظ البيانات
/// والعمليات المالية الحقيقية عبر EF Core وUnitOfWork بدون SQL Server.
/// </summary>
public sealed class PaymentFlowIntegrationTests
{
    [Fact]
    public async Task WalletTopUp_IsCreditedOnlyAfterConfirmation_AndOnlyOnce()
    {
        await using var database = await TestDatabase.CreateAsync();
        var (customer, wallet) = await SeedCustomerWithWalletAsync(database);

        var payment = new Payment(
            amount: 250m,
            method: PaymentMethod.CreditCard,
            type: PaymentType.WalletTopUp,
            userId: customer.UserId);

        database.Context.Payments.Add(payment);
        await database.Context.SaveChangesAsync();

        // قبل التأكيد: المحفظة لم تُشحن بعد.
        Assert.Equal(0m, wallet.Balance);
        Assert.Equal(PaymentStatus.Pending, payment.Status);

        var handler = new MarkPaymentAsSuccessCommandHandler(
            database.UnitOfWork,
            new OrderSettlementService(database.UnitOfWork));

        await handler.Handle(
            new MarkPaymentAsSuccessCommand(payment.PaymentId, "pi_test_wallet_topup"),
            CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var confirmedPayment = await database.Context.Payments
            .SingleAsync(p => p.PaymentId == payment.PaymentId);
        var creditedWallet = await database.Context.Wallets
            .SingleAsync(w => w.UserId == customer.UserId);

        Assert.Equal(PaymentStatus.Success, confirmedPayment.Status);
        Assert.Equal("pi_test_wallet_topup", confirmedPayment.TransactionReference);
        Assert.Equal(250m, creditedWallet.Balance);

        var depositTransactions = await database.Context.WalletTransactions
            .CountAsync(t => t.WalletId == creditedWallet.WalletId &&
                             t.Type == TransactionType.Deposit);

        Assert.Equal(1, depositTransactions);

        var confirmationLogs = await database.Context.AuditLogs
            .CountAsync(a => a.EntityId == payment.PaymentId &&
                             a.EntityName == EntityName.Payment &&
                             a.Action == ActionType.PaymentConfirmed);

        Assert.Equal(1, confirmationLogs);

        // نفس التأكيد مرة أخرى: لا شحن مزدوج.
        await handler.Handle(
            new MarkPaymentAsSuccessCommand(payment.PaymentId, "pi_test_wallet_topup"),
            CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var walletAfterDuplicate = await database.Context.Wallets
            .SingleAsync(w => w.UserId == customer.UserId);

        Assert.Equal(250m, walletAfterDuplicate.Balance);
        Assert.Equal(
            1,
            await database.Context.WalletTransactions
                .CountAsync(t => t.WalletId == walletAfterDuplicate.WalletId &&
                                 t.Type == TransactionType.Deposit));
    }

    [Fact]
    public async Task OrderRefund_ReversesSettlement_AndDoesNotCallStripeTwice()
    {
        await using var database = await TestDatabase.CreateAsync();
        var (customer, _) = await SeedCustomerWithWalletAsync(database);
        var (provider, providerWallet) = await SeedProviderWithWalletAsync(database);
        var order = await SeedAcceptedOrderAsync(database, customer, provider);

        var settlementService = new OrderSettlementService(database.UnitOfWork);
        var payment = new Payment(
            amount: 100m,
            method: PaymentMethod.CreditCard,
            type: PaymentType.OrderPayment,
            userId: customer.UserId,
            orderId: order.Id);

        payment.AttachExternalPayment("pi_test_order_100");

        database.Context.Payments.Add(payment);
        await database.Context.SaveChangesAsync();

        payment.MarkAsSuccess("pi_test_order_100");
        await settlementService.SettleAsync(payment, CancellationToken.None);
        await database.Context.SaveChangesAsync();

        // التسوية: 100 للمزوّد ثم خصم عمولة 10% => صافي 90.
        Assert.Equal(90m, providerWallet.Balance);
        Assert.NotNull(payment.SettledAt);
        Assert.Equal(
            2,
            await database.Context.WalletTransactions
                .CountAsync(t => t.WalletId == providerWallet.WalletId));

        var fakeGateway = new FakeExternalPaymentGateway();
        var refundService = new OrderRefundService(
            database.UnitOfWork,
            settlementService,
            fakeGateway);
        var refundHandler = new RefundPaymentCommandHandler(database.UnitOfWork, refundService);

        await refundHandler.Handle(
            new RefundPaymentCommand(payment.PaymentId),
            CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var refundedPayment = await database.Context.Payments
            .SingleAsync(p => p.PaymentId == payment.PaymentId);
        var walletAfterRefund = await database.Context.Wallets
            .SingleAsync(w => w.UserId == provider.UserId);

        Assert.Equal(PaymentStatus.Refunded, refundedPayment.Status);
        Assert.Equal(fakeGateway.RefundId, refundedPayment.ExternalRefundId);
        Assert.NotNull(refundedPayment.RefundedAt);
        Assert.Equal(0m, walletAfterRefund.Balance);

        Assert.Equal(1, fakeGateway.RefundCallCount);
        Assert.Equal("pi_test_order_100", fakeGateway.LastPaymentIntentId);
        Assert.Equal(100m, fakeGateway.LastAmount);

        Assert.Equal(
            4,
            await database.Context.WalletTransactions
                .CountAsync(t => t.WalletId == walletAfterRefund.WalletId));

        var providerReversal = await database.Context.WalletTransactions
            .SingleAsync(t => t.WalletId == walletAfterRefund.WalletId &&
                              t.Type == TransactionType.OrderEarningReversal &&
                              t.OrderId == order.Id);

        Assert.Equal(90m, providerReversal.Amount);

        // استدعاء الاسترداد مرة أخرى لا يعيد استدعاء Stripe ولا يخصم مرة ثانية.
        await refundHandler.Handle(
            new RefundPaymentCommand(payment.PaymentId),
            CancellationToken.None);

        Assert.Equal(1, fakeGateway.RefundCallCount);

        database.Context.ChangeTracker.Clear();

        var walletAfterDuplicateRefund = await database.Context.Wallets
            .SingleAsync(w => w.UserId == provider.UserId);

        Assert.Equal(0m, walletAfterDuplicateRefund.Balance);
        Assert.Equal(
            4,
            await database.Context.WalletTransactions
                .CountAsync(t => t.WalletId == walletAfterDuplicateRefund.WalletId));
    }

    [Fact]
    public async Task CashPayment_RefundAfterSettlement_IsRejected_AndWalletKeepsCommissionDebt()
    {
        await using var database = await TestDatabase.CreateAsync();
        var (customer, _) = await SeedCustomerWithWalletAsync(database);
        var (provider, providerWallet) = await SeedProviderWithWalletAsync(database);
        var order = await SeedAcceptedOrderAsync(database, customer, provider);

        var settlementService = new OrderSettlementService(database.UnitOfWork);
        var payment = new Payment(
            amount: 100m,
            method: PaymentMethod.Cash,
            type: PaymentType.OrderPayment,
            userId: customer.UserId,
            orderId: order.Id);

        database.Context.Payments.Add(payment);
        await database.Context.SaveChangesAsync();

        payment.MarkAsSuccess($"CASH-ORDER-{order.Id}-P{payment.PaymentId}");
        await settlementService.SettleAsync(payment, CancellationToken.None);
        await database.Context.SaveChangesAsync();

        // Cash: provider already holds 100 in hand; wallet should only carry -10 commission.
        Assert.Equal(-10m, providerWallet.Balance);

        var refundService = new OrderRefundService(
            database.UnitOfWork,
            settlementService,
            new FakeExternalPaymentGateway());
        var refundHandler = new RefundPaymentCommandHandler(database.UnitOfWork, refundService);

        var exception = await Assert.ThrowsAsync<BadRequestException>(() =>
            refundHandler.Handle(
                new RefundPaymentCommand(payment.PaymentId),
                CancellationToken.None));

        Assert.Equal("CASH_REFUND_NOT_ALLOWED_AFTER_SETTLEMENT", exception.Code);

        database.Context.ChangeTracker.Clear();

        var paymentAfter = await database.Context.Payments
            .SingleAsync(p => p.PaymentId == payment.PaymentId);
        var walletAfter = await database.Context.Wallets
            .SingleAsync(w => w.WalletId == providerWallet.WalletId);

        Assert.Equal(PaymentStatus.Success, paymentAfter.Status);
        Assert.Equal(-10m, walletAfter.Balance);
    }

    [Fact]
    public async Task SuccessfulCashPayment_AllowsAdministrativeComplaint_WithoutChangingWallet()
    {
        await using var database = await TestDatabase.CreateAsync();
        var (customer, _) = await SeedCustomerWithWalletAsync(database);
        var (provider, providerWallet) = await SeedProviderWithWalletAsync(database);
        var order = await SeedAcceptedOrderAsync(database, customer, provider);

        var admin = new User
        {
            UserId = 99,
            FirstName = "Test",
            LastName = "Admin",
            Email = "admin@example.com",
            HashedPassword = "not-used",
            Type = UserType.Admin,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        database.Context.Users.Add(admin);
        await database.Context.SaveChangesAsync();

        var settlementService = new OrderSettlementService(database.UnitOfWork);
        var payment = new Payment(
            amount: 100m,
            method: PaymentMethod.Cash,
            type: PaymentType.OrderPayment,
            userId: customer.UserId,
            orderId: order.Id);

        database.Context.Payments.Add(payment);
        await database.Context.SaveChangesAsync();

        payment.MarkAsSuccess($"CASH-ORDER-{order.Id}-P{payment.PaymentId}");
        await settlementService.SettleAsync(payment, CancellationToken.None);
        await database.Context.SaveChangesAsync();

        var createHandler = new CreatePaymentComplaintCommandHandler(
            database.UnitOfWork,
            new TestCurrentUserService { UserIdValue = customer.UserId, Role = nameof(UserType.Customer) });
        var complaintId = await createHandler.Handle(
            new CreatePaymentComplaintCommand(
                payment.PaymentId,
                customer.UserId,
                "الخدمة غير مطابقة للاتفاق"),
            CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var complaint = await database.Context.PaymentComplaints
            .SingleAsync(c => c.ComplaintId == complaintId);
        var paymentAfterComplaint = await database.Context.Payments
            .SingleAsync(p => p.PaymentId == payment.PaymentId);
        var walletAfterComplaint = await database.Context.Wallets
            .SingleAsync(w => w.WalletId == providerWallet.WalletId);

        Assert.Equal(PaymentComplaintStatus.Open, complaint.Status);
        Assert.Equal(PaymentStatus.Success, paymentAfterComplaint.Status);
        Assert.Equal(-10m, walletAfterComplaint.Balance);

        var resolveHandler = new ResolvePaymentComplaintCommandHandler(database.UnitOfWork);
        await resolveHandler.Handle(
            new ResolvePaymentComplaintCommand(complaintId, admin.UserId, "تمت المتابعة"),
            CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var resolved = await database.Context.PaymentComplaints
            .SingleAsync(c => c.ComplaintId == complaintId);
        var paymentAfterResolution = await database.Context.Payments
            .SingleAsync(p => p.PaymentId == payment.PaymentId);
        var walletAfterResolution = await database.Context.Wallets
            .SingleAsync(w => w.WalletId == providerWallet.WalletId);

        Assert.Equal(PaymentComplaintStatus.Resolved, resolved.Status);
        Assert.NotNull(resolved.ResolvedAt);
        Assert.Equal(PaymentStatus.Success, paymentAfterResolution.Status);
        Assert.Equal(-10m, walletAfterResolution.Balance);
    }

    private static async Task<(User Customer, Wallet Wallet)> SeedCustomerWithWalletAsync(
        TestDatabase database)
    {
        var customer = new User
        {
            UserId = 2,
            FirstName = "Test",
            LastName = "Customer",
            Email = "customer@example.com",
            HashedPassword = "not-used",
            Type = UserType.Customer,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var wallet = new Wallet(customer.UserId);

        database.Context.Users.Add(customer);
        database.Context.Wallets.Add(wallet);
        await database.Context.SaveChangesAsync();

        return (customer, wallet);
    }

    private static async Task<(Provider Provider, Wallet Wallet)> SeedProviderWithWalletAsync(
        TestDatabase database)
    {
        var providerUser = new User
        {
            UserId = 3,
            FirstName = "Test",
            LastName = "Provider",
            Email = "provider@example.com",
            HashedPassword = "not-used",
            Type = UserType.Provider,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var provider = new Provider
        {
            ProviderId = 1,
            UserId = providerUser.UserId,
            EncryptedNationalNumber = "12345678901234",
            IsAvailable = true
        };

        var wallet = new Wallet(providerUser.UserId);

        database.Context.Users.Add(providerUser);
        database.Context.Providers.Add(provider);
        database.Context.Wallets.Add(wallet);
        await database.Context.SaveChangesAsync();

        return (provider, wallet);
    }

    private static async Task<Order> SeedAcceptedOrderAsync(
        TestDatabase database,
        User customer,
        Provider provider)
    {
        var category = new Category
        {
            CategoryId = 1,
            Name = "اختبار",
            IsActive = true
        };

        var address = new Address
        {
            AddressId = 1,
            UserId = customer.UserId,
            Title = "المنزل",
            City = "القاهرة",
            Region = "مدينة نصر",
            Street = "شارع الاختبار",
            BuildingNumber = "1"
        };

        database.Context.Categories.Add(category);
        database.Context.Addresses.Add(address);
        await database.Context.SaveChangesAsync();

        var order = new Order
        {
            UserId = customer.UserId,
            CategoryId = category.CategoryId,
            AddressId = address.AddressId,
            ProblemDescription = "طلب اختبار لتسوية الدفع",
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        database.Context.Orders.Add(order);
        await database.Context.SaveChangesAsync();

        var offer = Offer.Create(
            order,
            provider.ProviderId,
            laborCost: 100m,
            materialCost: null,
            notes: "عرض اختبار",
            arrivalTime: DateTime.UtcNow.AddDays(1));

        database.Context.Offers.Add(offer);
        await database.Context.SaveChangesAsync();

        offer.Order = order;
        offer.Accept();
        order.AcceptOffer(offer.Id, 100m);
        await database.Context.SaveChangesAsync();

        return order;
    }
}

