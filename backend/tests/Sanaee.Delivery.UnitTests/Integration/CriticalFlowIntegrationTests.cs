using Core.Application.Common.Services;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Offers.Commands.AcceptOffer;
using Core.Application.Features.Offers.Commands.CreateOffer;
using Core.Application.Features.Offers.Dtos;
using Core.Application.Features.Orders.Commands.CancelOrderByCustomer;
using Core.Application.Features.Payments.Commands.ConfirmCashPayment;
using Core.Application.Features.Payments.Commands.CreatePayment;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Integration;

/// <summary>
/// اختبارات تكامل لأهم مسارات العمل على قاعدة SQLite حقيقية:
/// إنشاء عرض، قبول عرض، دفع نقدي/محفظة، إلغاء واسترداد، تسوية، وتدقيق.
/// </summary>
public sealed class CriticalFlowIntegrationTests
{
    [Fact]
    public async Task CreateOffer_PersistsPendingOfferWithExpiry()
    {
        await using var database = await TestDatabase.CreateAsync();
        var category = await TestDataSeeder.AddCategoryAsync(database.Context);
        var customer = await TestDataSeeder.AddCustomerAsync(database.Context);
        var (_, provider) = await TestDataSeeder.AddVerifiedProviderAsync(
            database.Context,
            category.CategoryId);
        var address = await TestDataSeeder.AddAddressAsync(database.Context, customer.UserId);
        var order = await TestDataSeeder.AddPendingOrderAsync(
            database.Context,
            customer,
            category,
            address);

        var handler = new CreateOfferCommandHandler(
            database.UnitOfWork,
            new TestCurrentUserService
            {
                UserIdValue = provider.UserId,
                ProviderId = provider.ProviderId,
                Role = nameof(UserType.Provider)
            });
        var offerId = await handler.Handle(
            new CreateOfferCommand(new CreateOfferDto
            {
                orderId = order.Id,
                notes = "عرض اختبار",
                laborCost = 150m,
                arrivalTime = DateTime.UtcNow.AddDays(1),
                materialCost = 25m
            }),
            CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var offer = await database.Context.Offers.SingleAsync(o => o.Id == offerId);

        Assert.Equal(order.Id, offer.OrderId);
        Assert.Equal(provider.ProviderId, offer.ProviderId);
        Assert.Equal(OfferStatus.Pending, offer.Status);
        Assert.Equal(150m, offer.LaborCost);
        Assert.Equal(25m, offer.MaterialCost);
        Assert.NotNull(offer.ExpiresAt);
        Assert.True(offer.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task AcceptOffer_SetsAgreedAmount_AndRejectsCompetingOffers()
    {
        await using var database = await TestDatabase.CreateAsync();
        var category = await TestDataSeeder.AddCategoryAsync(database.Context);
        var customer = await TestDataSeeder.AddCustomerAsync(database.Context, walletBalance: 200m);
        var (_, firstProvider) = await TestDataSeeder.AddVerifiedProviderAsync(
            database.Context,
            category.CategoryId,
            providerId: 1,
            userId: 3);
        var (_, secondProvider) = await TestDataSeeder.AddVerifiedProviderAsync(
            database.Context,
            category.CategoryId,
            providerId: 2,
            userId: 4);
        var address = await TestDataSeeder.AddAddressAsync(database.Context, customer.UserId);
        var order = await TestDataSeeder.AddPendingOrderAsync(
            database.Context,
            customer,
            category,
            address);

        var firstOfferHandler = new CreateOfferCommandHandler(
            database.UnitOfWork,
            new TestCurrentUserService
            {
                UserIdValue = firstProvider.UserId,
                ProviderId = firstProvider.ProviderId,
                Role = nameof(UserType.Provider)
            });
        var firstOfferId = await firstOfferHandler.Handle(
            new CreateOfferCommand(new CreateOfferDto
            {
                orderId = order.Id,
                notes = "عرض أول",
                laborCost = 150m,
                arrivalTime = DateTime.UtcNow.AddDays(1),
                materialCost = 25m
            }),
            CancellationToken.None);

        var secondOfferHandler = new CreateOfferCommandHandler(
            database.UnitOfWork,
            new TestCurrentUserService
            {
                UserIdValue = secondProvider.UserId,
                ProviderId = secondProvider.ProviderId,
                Role = nameof(UserType.Provider)
            });
        var secondOfferId = await secondOfferHandler.Handle(
            new CreateOfferCommand(new CreateOfferDto
            {
                orderId = order.Id,
                notes = "عرض ثانٍ",
                laborCost = 120m,
                arrivalTime = DateTime.UtcNow.AddDays(2),
                materialCost = null
            }),
            CancellationToken.None);

        var acceptHandler = new AcceptOfferCommandHandler(
            database.UnitOfWork,
            new TestCurrentUserService
            {
                UserIdValue = customer.UserId,
                Role = nameof(UserType.Customer)
            });
        await acceptHandler.Handle(
            new AcceptOfferCommand(firstOfferId),
            CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var acceptedOrder = await database.Context.Orders.SingleAsync(o => o.Id == order.Id);
        var acceptedOffer = await database.Context.Offers.SingleAsync(o => o.Id == firstOfferId);
        var rejectedOffer = await database.Context.Offers
            .IgnoreQueryFilters()
            .SingleAsync(o => o.Id == secondOfferId);

        Assert.Equal(OrderStatus.OfferAccepted, acceptedOrder.Status);
        Assert.Equal(firstOfferId, acceptedOrder.AcceptedOfferId);
        Assert.Equal(175m, acceptedOrder.AgreedAmount);
        Assert.Equal(OfferStatus.Accepted, acceptedOffer.Status);
        Assert.Null(acceptedOffer.ExpiresAt);
        Assert.Equal(OfferStatus.Rejected, rejectedOffer.Status);
    }

    [Fact]
    public async Task CashPayment_IsDisabled_ReturnsBadRequest()
    {
        await using var database = await TestDatabase.CreateAsync();
        var category = await TestDataSeeder.AddCategoryAsync(database.Context);
        var customer = await TestDataSeeder.AddCustomerAsync(database.Context, walletBalance: 200m);
        var (_, provider) = await TestDataSeeder.AddVerifiedProviderAsync(
            database.Context,
            category.CategoryId);
        var address = await TestDataSeeder.AddAddressAsync(database.Context, customer.UserId);
        var (order, _) = await TestDataSeeder.AddAcceptedOrderAsync(
            database.Context,
            customer,
            provider.ProviderId,
            category,
            address,
            laborCost: 175m);

        var notifications = new FakeNotificationService();
        var settlementService = new OrderSettlementService(database.UnitOfWork);
        var createPaymentHandler = new CreatePaymentCommandHandler(
            database.UnitOfWork,
            settlementService,
            notifications);

        await Assert.ThrowsAsync<BadRequestException>(() => createPaymentHandler.Handle(
            new CreatePaymentCommand(
                Amount: 175m,
                Method: PaymentMethod.Cash,
                Type: PaymentType.OrderPayment,
                UserId: customer.UserId,
                OrderId: order.Id),
            CancellationToken.None));
    }

    [Fact]
    public async Task WalletPayment_DebitsCustomer_SettlesProvider_AndIsIdempotent()
    {
        await using var database = await TestDatabase.CreateAsync();
        var category = await TestDataSeeder.AddCategoryAsync(database.Context);
        var customer = await TestDataSeeder.AddCustomerAsync(
            database.Context,
            walletBalance: 200m);
        var (_, provider) = await TestDataSeeder.AddVerifiedProviderAsync(
            database.Context,
            category.CategoryId);
        var address = await TestDataSeeder.AddAddressAsync(database.Context, customer.UserId);
        var (order, _) = await TestDataSeeder.AddAcceptedOrderAsync(
            database.Context,
            customer,
            provider.ProviderId,
            category,
            address,
            laborCost: 100m);

        var notifications = new FakeNotificationService();
        var settlementService = new OrderSettlementService(database.UnitOfWork);
        var handler = new CreatePaymentCommandHandler(
            database.UnitOfWork,
            settlementService,
            notifications);

        var command = new CreatePaymentCommand(
            Amount: 100m,
            Method: PaymentMethod.Wallet,
            Type: PaymentType.OrderPayment,
            UserId: customer.UserId,
            OrderId: order.Id,
            IdempotencyKey: "wallet-payment-key");

        var paymentId = await handler.Handle(command, CancellationToken.None);
        var duplicatePaymentId = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(paymentId, duplicatePaymentId);

        database.Context.ChangeTracker.Clear();

        var payment = await database.Context.Payments
            .SingleAsync(p => p.PaymentId == paymentId);
        var customerWallet = await database.Context.Wallets
            .SingleAsync(w => w.UserId == customer.UserId);
        var providerWallet = await database.Context.Wallets
            .SingleAsync(w => w.UserId == provider.UserId);

        Assert.Equal(PaymentStatus.Success, payment.Status);
        Assert.Equal("دفع داخلي من المحفظة", payment.TransactionReference);
        Assert.Equal(100m, customerWallet.Balance);
        Assert.Equal(90m, providerWallet.Balance);
        Assert.Equal(
            1,
            await database.Context.Payments.CountAsync(p => p.OrderId == order.Id));

        Assert.Equal(
            1,
            await database.Context.AuditLogs.CountAsync(a =>
                a.EntityId == paymentId &&
                a.EntityName == EntityName.Payment &&
                a.Action == ActionType.PaymentCreated));
    }

    [Fact]
    public async Task CustomerCancellation_RefundsWalletPayment_AndReversesSettlement()
    {
        await using var database = await TestDatabase.CreateAsync();
        var category = await TestDataSeeder.AddCategoryAsync(database.Context);
        var customer = await TestDataSeeder.AddCustomerAsync(
            database.Context,
            walletBalance: 200m);
        var (_, provider) = await TestDataSeeder.AddVerifiedProviderAsync(
            database.Context,
            category.CategoryId);
        var address = await TestDataSeeder.AddAddressAsync(database.Context, customer.UserId);
        var (order, _) = await TestDataSeeder.AddAcceptedOrderAsync(
            database.Context,
            customer,
            provider.ProviderId,
            category,
            address,
            laborCost: 100m);

        var settlementService = new OrderSettlementService(database.UnitOfWork);
        var createPaymentHandler = new CreatePaymentCommandHandler(
            database.UnitOfWork,
            settlementService,
            new FakeNotificationService());

        var paymentId = await createPaymentHandler.Handle(
            new CreatePaymentCommand(
                100m,
                PaymentMethod.Wallet,
                PaymentType.OrderPayment,
                customer.UserId,
                order.Id),
            CancellationToken.None);

        var reason = new CancelationReason
        {
            ReasonId = 1,
            Text = "تغيير الخطة",
            ApplicableTo = UserType.Customer
        };

        database.Context.CancelationReasons.Add(reason);
        await database.Context.SaveChangesAsync();

        var refundService = new OrderRefundService(
            database.UnitOfWork,
            settlementService,
            new FakeExternalPaymentGateway());

        var cancelHandler = new CancelOrderByCustomerCommandHandler(
            database.UnitOfWork,
            refundService,
            new TestCurrentUserService
            {
                UserIdValue = customer.UserId,
                Role = nameof(UserType.Customer)
            });

        await cancelHandler.Handle(
            new CancelOrderByCustomerCommand(
                order.Id,
                reason.ReasonId,
                "إلغاء اختباري"),
            CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var cancelledOrder = await database.Context.Orders.SingleAsync(o => o.Id == order.Id);
        var refundedPayment = await database.Context.Payments
            .SingleAsync(p => p.PaymentId == paymentId);
        var customerWallet = await database.Context.Wallets
            .SingleAsync(w => w.UserId == customer.UserId);
        var providerWallet = await database.Context.Wallets
            .SingleAsync(w => w.UserId == provider.UserId);

        Assert.Equal(OrderStatus.Cancelled, cancelledOrder.Status);
        Assert.NotNull(cancelledOrder.UpdatedAt);
        Assert.Equal(PaymentStatus.Refunded, refundedPayment.Status);
        Assert.NotNull(refundedPayment.RefundedAt);
        Assert.Equal(200m, customerWallet.Balance);
        Assert.Equal(0m, providerWallet.Balance);

        Assert.Equal(
            1,
            await database.Context.WalletTransactions.CountAsync(t =>
                t.WalletId == customerWallet.WalletId &&
                t.Type == TransactionType.Refund &&
                t.OrderId == order.Id));

        Assert.Equal(
            1,
            await database.Context.AuditLogs.CountAsync(a =>
                a.EntityId == paymentId &&
                a.EntityName == EntityName.Payment &&
                a.Action == ActionType.PaymentRefunded));

        Assert.Equal(
            1,
            await database.Context.OrderStatusHistories.CountAsync(h =>
                h.OrderId == order.Id &&
                h.Status == OrderStatus.Cancelled));
    }
}
