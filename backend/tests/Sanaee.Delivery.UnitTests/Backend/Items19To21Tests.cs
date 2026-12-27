using Application.Features.Providers.Profiles;
using Application.Features.Users.Commands.DeActivateUser;
using AutoMapper;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Application.Features.AuditLogs.Queries.GetAuditLogs;
using Core.Application.Features.Providers.Queries.GetProviderById;
using Core.Application.Features.Users.Commands.ActivateUser;
using Core.Application.Features.Users.Commands.DeActivateUser;
using Core.Application.Features.Wallets.Commands.AdminWalletOperations;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Backend;

public sealed class Items19To21Tests
{
    [Fact]
    public async Task AuditLogSummary_UsesActorTypeAndSingleSummaryQuery()
    {
        await using var database = await TestDatabase.CreateAsync();

        var admin = CreateUser(1, "Admin", UserType.Admin);
        var provider = CreateUser(2, "Provider", UserType.Provider);
        var customer = CreateUser(3, "Customer", UserType.Customer);

        database.Context.Users.AddRange(admin, provider, customer);
        database.Context.AuditLogs.AddRange(
            new AuditLog
            {
                EntityName = EntityName.User,
                EntityId = 10,
                Action = ActionType.Update,
                Reason = "admin update",
                PerformedById = admin.UserId,
                IsSelfAction = false,
                CreatedDate = DateTime.UtcNow.AddHours(-1)
            },
            new AuditLog
            {
                EntityName = EntityName.Wallet,
                EntityId = 20,
                Action = ActionType.AdminWalletAdjustment,
                Reason = "provider action",
                PerformedById = provider.UserId,
                IsSelfAction = false,
                CreatedDate = DateTime.UtcNow.AddDays(-2)
            },
            new AuditLog
            {
                EntityName = EntityName.Order,
                EntityId = 30,
                Action = ActionType.Canellation,
                Reason = "customer self action",
                PerformedById = customer.UserId,
                IsSelfAction = true,
                CreatedDate = DateTime.UtcNow.AddDays(-3)
            });

        await database.Context.SaveChangesAsync();
        database.Context.ChangeTracker.Clear();

        var handler = new GetAuditLogsQueryHandler(database.UnitOfWork);

        var page = await handler.Handle(
            new GetAuditLogsQuery(PageNumber: 1, PageSize: 10),
            CancellationToken.None);

        Assert.Equal(3, page.TotalCount);
        Assert.Equal(1, page.Summary.AdminActions);
        Assert.Equal(1, page.Summary.SelfActions);
        Assert.Equal(1, page.Summary.Last24Hours);
        Assert.Equal(3, page.Summary.DistinctEntities);

        var numericSearch = await handler.Handle(
            new GetAuditLogsQuery(SearchTerm: "20"),
            CancellationToken.None);

        Assert.Single(numericSearch.Items);
        Assert.Equal(20, numericSearch.Items[0].EntityId);
    }

    [Fact]
    public async Task UserActivation_RejectsCustomersAndAllowsProviders()
    {
        await using var database = await TestDatabase.CreateAsync();

        var admin = CreateUser(1, "Admin", UserType.Admin);
        var customer = CreateUser(2, "Customer", UserType.Customer);
        var provider = CreateUser(3, "Provider", UserType.Provider, isActive: false);

        database.Context.Users.AddRange(admin, customer, provider);
        await database.Context.SaveChangesAsync();

        var activate = new ActivateUserCommandHandler(database.UnitOfWork);
        var deactivate = new DeActivateUserCommandHandler(database.UnitOfWork);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            activate.Handle(new ActivateUserCommand(customer.UserId, admin.UserId), CancellationToken.None));

        await Assert.ThrowsAsync<BadRequestException>(() =>
            deactivate.Handle(new DeActivateUserCommand(customer.UserId, admin.UserId), CancellationToken.None));

        await activate.Handle(
            new ActivateUserCommand(provider.UserId, admin.UserId),
            CancellationToken.None);

        Assert.True(provider.IsActive);

        await deactivate.Handle(
            new DeActivateUserCommand(provider.UserId, admin.UserId),
            CancellationToken.None);

        Assert.False(provider.IsActive);

        var auditActions = await database.Context.AuditLogs
            .Where(log => log.EntityId == provider.UserId && log.EntityName == EntityName.User)
            .Select(log => log.Action)
            .ToListAsync();

        Assert.Contains(ActionType.Activate, auditActions);
        Assert.Contains(ActionType.DeActivate, auditActions);
    }

    [Fact]
    public async Task PublicProviderMapping_ReturnsUserNames()
    {
        await using var database = await TestDatabase.CreateAsync();

        var user = CreateUser(20, "Mohamed", UserType.Provider);
        user.LastName = "Hassan";
        var provider = new Provider
        {
            ProviderId = 30,
            UserId = user.UserId,
            EncryptedNationalNumber = TestSecurity.Encryption().Encrypt("11111111111111"),
            NationalNumberHash = TestSecurity.BlindIndex().Compute("11111111111111"),
            NationalNumberLast4 = "1111",
            IsAvailable = true
        };

        database.Context.Users.Add(user);
        database.Context.Providers.Add(provider);
        await database.Context.SaveChangesAsync();
        database.Context.ChangeTracker.Clear();

        var mapper = new MapperConfiguration(
            cfg => cfg.AddProfile<ProviderMappingProfile>(),
            NullLoggerFactory.Instance).CreateMapper();

        var handler = new GetProviderByIdQueryHandler(database.UnitOfWork, mapper, TestSecurity.Encryption());
        var result = await handler.Handle(new GetProviderByIdQuery(provider.ProviderId), CancellationToken.None);

        Assert.Equal("Mohamed", result.FirstName);
        Assert.Equal("Hassan", result.LastName);
        Assert.Equal("11111111111111", result.NationalNumber);
        Assert.True(result.IsAvailable);
    }

    [Fact]
    public async Task AdminWalletAdjustment_WorksOnFrozenWallet()
    {
        await using var database = await TestDatabase.CreateAsync();

        var admin = CreateUser(1, "Admin", UserType.Admin);
        var owner = CreateUser(2, "WalletOwner", UserType.Provider);

        var wallet = new Wallet(owner.UserId);
        wallet.Deposit(100m);
        wallet.Freeze();

        database.Context.Users.AddRange(admin, owner);
        database.Context.Wallets.Add(wallet);
        await database.Context.SaveChangesAsync();

        var handler = new AdjustWalletBalanceCommandHandler(database.UnitOfWork, new TestCurrentUserService { UserIdValue = admin.UserId, Role = nameof(UserType.Admin) });

        var afterDeposit = await handler.Handle(
            new AdjustWalletBalanceCommand(wallet.WalletId, 25m, true, admin.UserId, "تصحيح"),
            CancellationToken.None);

        Assert.Equal(125m, afterDeposit);

        var afterWithdraw = await handler.Handle(
            new AdjustWalletBalanceCommand(wallet.WalletId, 50m, false, admin.UserId, "تصحيح"),
            CancellationToken.None);

        Assert.Equal(75m, afterWithdraw);
        Assert.False(wallet.IsActive);

        var transactions = await database.Context.WalletTransactions
            .Where(item => item.WalletId == wallet.WalletId)
            .OrderBy(item => item.TransactionId)
            .ToListAsync();

        Assert.Equal(2, transactions.Count);
        Assert.All(transactions, item => Assert.Equal(TransactionType.AdminAdjustment, item.Type));
    }

    [Fact]
    public async Task Settlement_DoesNotSaveNewWalletBeforeTheEndOfTheOperation()
    {
        await using var database = await TestDatabase.CreateAsync();

        var customer = CreateUser(10, "Customer", UserType.Customer);
        var providerUser = CreateUser(20, "Provider", UserType.Provider);
        var provider = new Provider
        {
            ProviderId = 30,
            UserId = providerUser.UserId,
            EncryptedNationalNumber = "22222222222222",
            IsAvailable = true
        };

        var category = new Category { CategoryId = 40, Name = "Test", IsActive = true };
        var address = new Address
        {
            AddressId = 60,
            UserId = customer.UserId,
            Title = "Home",
            City = "Cairo",
            Region = "Nasr City",
            Street = "Street",
            BuildingNumber = "1"
        };

        database.Context.Users.AddRange(customer, providerUser);
        database.Context.Providers.Add(provider);
        database.Context.Categories.Add(category);
        database.Context.Addresses.Add(address);
        await database.Context.SaveChangesAsync();

        var order = new Order
        {
            Id = 100,
            UserId = customer.UserId,
            CategoryId = category.CategoryId,
            AddressId = address.AddressId,
            ProblemDescription = "Test settlement",
            Status = OrderStatus.Pending,
            AcceptedOfferId = null,
            CreatedAt = DateTime.UtcNow
        };

        database.Context.Orders.Add(order);
        await database.Context.SaveChangesAsync();

        var offer = new Offer
        {
            Id = 200,
            OrderId = order.Id,
            ProviderId = provider.ProviderId,
            LaborCost = 100m,
            Status = OfferStatus.Accepted,
            ArrivalTime = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow
        };

        database.Context.Offers.Add(offer);
        await database.Context.SaveChangesAsync();

        // ربط العرض المقبول بالطلب بعد حفظهما، لتجنّب dependency دائرية بين
        // Order.AcceptedOfferId وOffer.OrderId أثناء SaveChanges واحد.
        order.AcceptedOfferId = offer.Id;
        order.Status = OrderStatus.OfferAccepted;
        await database.Context.SaveChangesAsync();

        var payment = new Payment(
            amount: 100m,
            method: PaymentMethod.CreditCard,
            type: PaymentType.OrderPayment,
            userId: customer.UserId,
            orderId: order.Id);

        payment.MarkAsSuccess("TEST-SETTLEMENT");

        database.Context.Payments.Add(payment);
        await database.Context.SaveChangesAsync();

        var settlement = new OrderSettlementService(database.UnitOfWork);

        await settlement.SettleAsync(payment, CancellationToken.None);

        // لا يجب أن تُحفظ المحفظة الجديدة في منتصف التسوية.
        Assert.Equal(0, await database.Context.Wallets.CountAsync());

        await database.UnitOfWork.CompleteAsync(CancellationToken.None);

        var savedWallet = await database.Context.Wallets
            .SingleAsync(item => item.UserId == providerUser.UserId);

        Assert.Equal(90m, savedWallet.Balance);
        Assert.Equal(2, await database.Context.WalletTransactions.CountAsync());
    }

    private static User CreateUser(int id, string firstName, UserType type, bool isActive = true)
    {
        return new User
        {
            UserId = id,
            FirstName = firstName,
            LastName = "Test",
            Email = $"{firstName.ToLowerInvariant()}@example.com",
            HashedPassword = "not-used",
            Type = type,
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow
        };
    }
}

