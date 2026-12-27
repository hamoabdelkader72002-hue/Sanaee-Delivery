using Core.Application.Common.Exceptions;
using Core.Application.Features.Orders.Commands.CreateOrder;
using Core.Application.Features.Orders.Commands.InProgressOrder;
using Core.Application.Features.Orders.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Orders;

public sealed class OrderValidationAndActorTests
{
    [Fact]
    public async Task CreateOrder_WithInactiveCategory_ReturnsBadRequest()
    {
        await using var database = await TestDatabase.CreateAsync();
        await SeedCustomerAndAddressAsync(database, categoryIsActive: false);

        var handler = new CreatedOrderCommandHandler(database.UnitOfWork);

        await Assert.ThrowsAsync<BadRequestException>(() => handler.Handle(
            new CreatedOrderCommand(
                new CreateOrderDto
                {
                    CategoryId = 40,
                    AddressId = 60,
                    ProblemDescription = "تسريب مياه"
                },
                UserId: 10),
            CancellationToken.None));
    }

    [Fact]
    public async Task CreateOrder_WithAddressOfAnotherUser_ReturnsBadRequest()
    {
        await using var database = await TestDatabase.CreateAsync();
        await SeedCustomerAndAddressAsync(database, categoryIsActive: true);

        var handler = new CreatedOrderCommandHandler(database.UnitOfWork);

        await Assert.ThrowsAsync<BadRequestException>(() => handler.Handle(
            new CreatedOrderCommand(
                new CreateOrderDto
                {
                    CategoryId = 40,
                    AddressId = 60,
                    ProblemDescription = "تسريب مياه"
                },
                UserId: 11),
            CancellationToken.None));
    }

    [Fact]
    public async Task CreateOrder_WithValidReferences_RecordsCustomerAsActor()
    {
        await using var database = await TestDatabase.CreateAsync();
        await SeedCustomerAndAddressAsync(database, categoryIsActive: true);

        var handler = new CreatedOrderCommandHandler(database.UnitOfWork);

        var orderId = await handler.Handle(
            new CreatedOrderCommand(
                new CreateOrderDto
                {
                    CategoryId = 40,
                    AddressId = 60,
                    ProblemDescription = "تسريب مياه",
                    VisitingTime = DateTime.UtcNow.AddDays(1)
                },
                UserId: 10),
            CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var history = await database.Context.OrderStatusHistories
            .SingleAsync(h => h.OrderId == orderId && h.Status == OrderStatus.Pending);

        Assert.Equal(10, history.UserId);
        Assert.Equal(UserType.Customer, history.PerformedByType);
    }

    [Fact]
    public async Task StartOrder_RecordsProviderAsActor_NotOrderOwner()
    {
        await using var database = await TestDatabase.CreateAsync();
        await SeedAcceptedOrderAsync(database);

        var handler = new InProgressOrderCommandHandler(
            database.UnitOfWork,
            new TestCurrentUserService { UserIdValue = 20, Role = nameof(UserType.Provider) });

        await handler.Handle(new InProgressOrderCommand(OrderId: 100), CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var history = await database.Context.OrderStatusHistories
            .SingleAsync(h => h.OrderId == 100 && h.Status == OrderStatus.InProgress);

        Assert.Equal(20, history.UserId);
        Assert.Equal(UserType.Provider, history.PerformedByType);
    }

    private static async Task SeedCustomerAndAddressAsync(
        TestDatabase database,
        bool categoryIsActive)
    {
        var customer = new User
        {
            UserId = 10,
            FirstName = "Test",
            LastName = "Customer",
            Email = "customer@example.com",
            HashedPassword = "not-used",
            Type = UserType.Customer,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var otherCustomer = new User
        {
            UserId = 11,
            FirstName = "Other",
            LastName = "Customer",
            Email = "other@example.com",
            HashedPassword = "not-used",
            Type = UserType.Customer,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var category = new Category
        {
            CategoryId = 40,
            Name = "Plumbing",
            IsActive = categoryIsActive
        };

        var address = new Address
        {
            AddressId = 60,
            UserId = customer.UserId,
            Title = "Home",
            City = "Cairo",
            Region = "Nasr City",
            Street = "Street 1",
            BuildingNumber = "1"
        };

        database.Context.Users.AddRange(customer, otherCustomer);
        database.Context.Categories.Add(category);
        database.Context.Addresses.Add(address);

        var customerWallet = new Wallet(customer.UserId);
        customerWallet.Deposit(100m);
        var otherWallet = new Wallet(otherCustomer.UserId);
        otherWallet.Deposit(100m);
        database.Context.Wallets.AddRange(customerWallet, otherWallet);

        await database.Context.SaveChangesAsync();
    }

    private static async Task SeedAcceptedOrderAsync(TestDatabase database)
    {
        await SeedCustomerAndAddressAsync(database, categoryIsActive: true);

        var providerUser = new User
        {
            UserId = 20,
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
            ProviderId = 30,
            UserId = providerUser.UserId,
            EncryptedNationalNumber = "12345678901234",
            IsAvailable = true
        };

        database.Context.Users.Add(providerUser);
        database.Context.Providers.Add(provider);
        await database.Context.SaveChangesAsync();

        var order = new Order
        {
            Id = 100,
            UserId = 10,
            CategoryId = 40,
            AddressId = 60,
            ProblemDescription = "طلب اختبار",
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

        database.Context.ChangeTracker.Clear();
    }
}
