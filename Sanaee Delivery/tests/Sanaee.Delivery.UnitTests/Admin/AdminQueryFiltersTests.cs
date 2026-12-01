using AutoMapper;
using Application.Features.Providers.Profiles;
using Core.Application.Features.Orders.Profiles;
using Core.Application.Features.Orders.Queries.GetAllOrdersByCustomer;
using Core.Application.Features.Orders.Queries.GetAllOrdersForAdmin;
using Core.Application.Features.Providers.Queries.GetAllProviders;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Admin;

public sealed class AdminQueryFiltersTests
{
    [Fact]
    public async Task Providers_SearchByNamePhoneAndNationalNumber_ReturnsMatchingProvider()
    {
        await using var database = await TestDatabase.CreateAsync();
        await SeedAsync(database);
        var handler = new GetAllProvidersQueryHandler(database.UnitOfWork, CreateMapper());

        var byName = await handler.Handle(
            new GetAllProvidersQuery(SearchTerm: "Mohamed"),
            CancellationToken.None);
        Assert.Single(byName.Items);
        Assert.Equal(30, byName.Items[0].ProviderId);
        Assert.Equal("+201234567890", byName.Items[0].PhoneNumber);

        var byPhone = await handler.Handle(
            new GetAllProvidersQuery(SearchTerm: "987654"),
            CancellationToken.None);
        Assert.Single(byPhone.Items);
        Assert.Equal(31, byPhone.Items[0].ProviderId);

        var byNationalNumber = await handler.Handle(
            new GetAllProvidersQuery(SearchTerm: "11111111111111"),
            CancellationToken.None);
        Assert.Single(byNationalNumber.Items);
        Assert.Equal(30, byNationalNumber.Items[0].ProviderId);
    }

    [Fact]
    public async Task Providers_FiltersByCategoryStatusAndDate()
    {
        await using var database = await TestDatabase.CreateAsync();
        await SeedAsync(database);
        var handler = new GetAllProvidersQueryHandler(database.UnitOfWork, CreateMapper());

        var byCategory = await handler.Handle(
            new GetAllProvidersQuery(CategoryId: 41),
            CancellationToken.None);
        Assert.Single(byCategory.Items);
        Assert.Equal(31, byCategory.Items[0].ProviderId);

        var inactive = await handler.Handle(
            new GetAllProvidersQuery(IsActive: false),
            CancellationToken.None);
        Assert.Single(inactive.Items);
        Assert.Equal(31, inactive.Items[0].ProviderId);

        var byDate = await handler.Handle(
            new GetAllProvidersQuery(FromDate: new DateTime(2026, 2, 1)),
            CancellationToken.None);
        Assert.Single(byDate.Items);
        Assert.Equal(31, byDate.Items[0].ProviderId);

        var none = await handler.Handle(
            new GetAllProvidersQuery(SearchTerm: "ZZZZ"),
            CancellationToken.None);
        Assert.Empty(none.Items);
    }

    [Fact]
    public async Task AdminOrders_SearchByOrderNumberCustomerNameAndPhone()
    {
        await using var database = await TestDatabase.CreateAsync();
        await SeedAsync(database);
        var handler = new GetAllOrdersForAdminQueryHandler(database.UnitOfWork, CreateMapper());

        var byOrderNumber = await handler.Handle(
            new GetAllOrdersForAdminQuery(SearchTerm: "100"),
            CancellationToken.None);
        Assert.Single(byOrderNumber.Items);
        Assert.Equal(100, byOrderNumber.Items[0].OrderId);

        var byCustomerName = await handler.Handle(
            new GetAllOrdersForAdminQuery(SearchTerm: "Mona"),
            CancellationToken.None);
        Assert.Single(byCustomerName.Items);
        Assert.Equal(101, byCustomerName.Items[0].OrderId);

        var byPhone = await handler.Handle(
            new GetAllOrdersForAdminQuery(SearchTerm: "444444"),
            CancellationToken.None);
        Assert.Single(byPhone.Items);
        Assert.Equal(101, byPhone.Items[0].OrderId);

        var none = await handler.Handle(
            new GetAllOrdersForAdminQuery(SearchTerm: "ZZZZ"),
            CancellationToken.None);
        Assert.Empty(none.Items);
    }

    [Fact]
    public async Task AdminOrders_FiltersByStatusCategoryAndDate()
    {
        await using var database = await TestDatabase.CreateAsync();
        await SeedAsync(database);
        var handler = new GetAllOrdersForAdminQueryHandler(database.UnitOfWork, CreateMapper());

        var completed = await handler.Handle(
            new GetAllOrdersForAdminQuery(Status: OrderStatus.Completed),
            CancellationToken.None);
        Assert.Single(completed.Items);
        Assert.Equal(100, completed.Items[0].OrderId);

        var byCategory = await handler.Handle(
            new GetAllOrdersForAdminQuery(CategoryId: 40),
            CancellationToken.None);
        Assert.Equal(new[] { 102, 100 }, byCategory.Items.Select(order => order.OrderId));

        var byDate = await handler.Handle(
            new GetAllOrdersForAdminQuery(
                FromDate: new DateTime(2026, 2, 1),
                ToDate: new DateTime(2026, 2, 28)),
            CancellationToken.None);
        Assert.Single(byDate.Items);
        Assert.Equal(101, byDate.Items[0].OrderId);

        var combined = await handler.Handle(
            new GetAllOrdersForAdminQuery(
                Status: OrderStatus.InProgress,
                CategoryId: 41),
            CancellationToken.None);
        Assert.Single(combined.Items);
        Assert.Equal(101, combined.Items[0].OrderId);
    }

    [Fact]
    public async Task AdminLists_IncludeSoftDeletedUsersAndCategories()
    {
        await using var database = await TestDatabase.CreateAsync();
        await SeedAsync(database);

        var deletedCustomer = await database.Context.Users
            .IgnoreQueryFilters()
            .SingleAsync(user => user.UserId == 11);

        var deletedProviderUser = await database.Context.Users
            .IgnoreQueryFilters()
            .SingleAsync(user => user.UserId == 21);

        var deletedCategory = await database.Context.Categories
            .IgnoreQueryFilters()
            .SingleAsync(category => category.CategoryId == 40);

        deletedCustomer.IsDeleted = true;
        deletedCustomer.DeletedAt = DateTime.UtcNow;
        deletedProviderUser.IsDeleted = true;
        deletedProviderUser.DeletedAt = DateTime.UtcNow;
        deletedCategory.IsDeleted = true;
        deletedCategory.DeletedAt = DateTime.UtcNow;

        await database.Context.SaveChangesAsync();
        database.Context.ChangeTracker.Clear();

        var ordersHandler = new GetAllOrdersForAdminQueryHandler(database.UnitOfWork, CreateMapper());

        var deletedUserOrder = await ordersHandler.Handle(
            new GetAllOrdersForAdminQuery(SearchTerm: "Mona"),
            CancellationToken.None);

        Assert.Single(deletedUserOrder.Items);
        Assert.Equal(101, deletedUserOrder.Items[0].OrderId);
        Assert.True(deletedUserOrder.Items[0].IsUserDeleted);

        var deletedCategoryOrders = await ordersHandler.Handle(
            new GetAllOrdersForAdminQuery(CategoryId: 40),
            CancellationToken.None);

        Assert.Equal(new[] { 102, 100 }, deletedCategoryOrders.Items.Select(order => order.OrderId));
        Assert.All(deletedCategoryOrders.Items, order => Assert.True(order.IsCategoryDeleted));

        var providersHandler = new GetAllProvidersQueryHandler(database.UnitOfWork, CreateMapper());

        var deletedProvider = await providersHandler.Handle(
            new GetAllProvidersQuery(SearchTerm: "Sara"),
            CancellationToken.None);

        Assert.Single(deletedProvider.Items);
        Assert.Equal(31, deletedProvider.Items[0].ProviderId);
        Assert.True(deletedProvider.Items[0].IsUserDeleted);
    }

    [Fact]
    public async Task CustomerOrders_DefaultExcludesCompletedAndCancelled()
    {
        await using var database = await TestDatabase.CreateAsync();
        await SeedAsync(database);
        var handler = new GetAllOrdersByCustomerQueryHandler(database.UnitOfWork, CreateMapper());

        var active = await handler.Handle(
            new GetAllOrdersByCustomerQuery(CustomerId: 10),
            CancellationToken.None);
        Assert.Single(active);
        Assert.Equal(103, active[0].OrderId);

        var completed = await handler.Handle(
            new GetAllOrdersByCustomerQuery(CustomerId: 10, Status: OrderStatus.Completed),
            CancellationToken.None);
        Assert.Single(completed);
        Assert.Equal(100, completed[0].OrderId);

        var cancelled = await handler.Handle(
            new GetAllOrdersByCustomerQuery(CustomerId: 10, Status: OrderStatus.Cancelled),
            CancellationToken.None);
        Assert.Single(cancelled);
        Assert.Equal(102, cancelled[0].OrderId);
    }

    [Fact]
    public async Task CustomerOrders_SearchAndFiltersWork()
    {
        await using var database = await TestDatabase.CreateAsync();
        await SeedAsync(database);
        var handler = new GetAllOrdersByCustomerQueryHandler(database.UnitOfWork, CreateMapper());

        var byOrderNumber = await handler.Handle(
            new GetAllOrdersByCustomerQuery(CustomerId: 10, SearchTerm: "103"),
            CancellationToken.None);
        Assert.Single(byOrderNumber);
        Assert.Equal(103, byOrderNumber[0].OrderId);

        var byCategory = await handler.Handle(
            new GetAllOrdersByCustomerQuery(CustomerId: 10, SearchTerm: "Electrical"),
            CancellationToken.None);
        Assert.Single(byCategory);
        Assert.Equal(103, byCategory[0].OrderId);

        var byDate = await handler.Handle(
            new GetAllOrdersByCustomerQuery(
                CustomerId: 11,
                FromDate: new DateTime(2026, 2, 1),
                ToDate: new DateTime(2026, 2, 28)),
            CancellationToken.None);
        Assert.Single(byDate);
        Assert.Equal(101, byDate[0].OrderId);

        var none = await handler.Handle(
            new GetAllOrdersByCustomerQuery(CustomerId: 10, SearchTerm: "ZZZZ"),
            CancellationToken.None);
        Assert.Empty(none);
    }

    [Fact]
    public async Task Lists_PaginateFilteredResults()
    {
        await using var database = await TestDatabase.CreateAsync();
        await SeedAsync(database);

        var providerHandler = new GetAllProvidersQueryHandler(database.UnitOfWork, CreateMapper());
        var providers = await providerHandler.Handle(
            new GetAllProvidersQuery(PageNumber: 1, PageSize: 1),
            CancellationToken.None);
        Assert.Equal(2, providers.TotalCount);
        Assert.Equal(31, providers.Items[0].ProviderId);

        var ordersHandler = new GetAllOrdersForAdminQueryHandler(database.UnitOfWork, CreateMapper());
        var orders = await ordersHandler.Handle(
            new GetAllOrdersForAdminQuery(PageNumber: 2, PageSize: 2),
            CancellationToken.None);
        Assert.Equal(4, orders.TotalCount);
        Assert.Equal(new[] { 101, 100 }, orders.Items.Select(order => order.OrderId));
    }

    private static IMapper CreateMapper()
    {
        var configuration = new MapperConfiguration(
            cfg =>
            {
                cfg.AddProfile<ProviderMappingProfile>();
                cfg.AddProfile<OrderMappingProfile>();
            },
            NullLoggerFactory.Instance);

        return configuration.CreateMapper();
    }

    private static async Task SeedAsync(TestDatabase database)
    {
        var customer10 = new User
        {
            UserId = 10,
            FirstName = "Ahmed",
            LastName = "Ali",
            Email = "ahmed@example.com",
            Password = "not-used",
            Type = UserType.Customer,
            IsActive = true,
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        var customer11 = new User
        {
            UserId = 11,
            FirstName = "Mona",
            LastName = "Sayed",
            Email = "mona@example.com",
            Password = "not-used",
            Type = UserType.Customer,
            IsActive = true,
            CreatedAt = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        var providerUser20 = new User
        {
            UserId = 20,
            FirstName = "Mohamed",
            LastName = "Hassan",
            Email = "mohamed@example.com",
            Password = "not-used",
            Type = UserType.Provider,
            IsActive = true,
            CreatedAt = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc)
        };

        var providerUser21 = new User
        {
            UserId = 21,
            FirstName = "Sara",
            LastName = "Ibrahim",
            Email = "sara@example.com",
            Password = "not-used",
            Type = UserType.Provider,
            IsActive = false,
            CreatedAt = new DateTime(2026, 2, 15, 0, 0, 0, DateTimeKind.Utc)
        };

        var phones = new[]
        {
            new UserPhone { PhoneId = 1, UserId = 10, PhoneNumber = "+203333333333", IsDefault = true },
            new UserPhone { PhoneId = 2, UserId = 11, PhoneNumber = "+204444444444", IsDefault = true },
            new UserPhone { PhoneId = 3, UserId = 20, PhoneNumber = "+201234567890", IsDefault = true },
            new UserPhone { PhoneId = 4, UserId = 21, PhoneNumber = "+209876543210", IsDefault = true }
        };

        var providers = new[]
        {
            new Provider
            {
                ProviderId = 30,
                UserId = 20,
                NationalNumber = "11111111111111",
                IsAvailable = true
            },
            new Provider
            {
                ProviderId = 31,
                UserId = 21,
                NationalNumber = "22222222222222",
                IsAvailable = false
            }
        };

        var categories = new[]
        {
            new Category { CategoryId = 40, Name = "Plumbing", IsActive = true },
            new Category { CategoryId = 41, Name = "Electrical", IsActive = true }
        };

        var providerCategories = new[]
        {
            new ProviderCategory { ProviderCategoryId = 50, ProviderId = 30, CategoryId = 40, YearsOfExperience = 5 },
            new ProviderCategory { ProviderCategoryId = 51, ProviderId = 31, CategoryId = 41, YearsOfExperience = 3 }
        };

        var addresses = new[]
        {
            new Address
            {
                AddressId = 60,
                UserId = 10,
                Title = "Home",
                City = "Cairo",
                Region = "Nasr City",
                Street = "Street 1",
                BuildingNumber = "1"
            },
            new Address
            {
                AddressId = 61,
                UserId = 11,
                Title = "Work",
                City = "Giza",
                Region = "Dokki",
                Street = "Street 2",
                BuildingNumber = "2"
            }
        };

        var orders = new[]
        {
            new Order
            {
                Id = 100,
                UserId = 10,
                CategoryId = 40,
                AddressId = 60,
                ProblemDescription = "Leaking pipe",
                Status = OrderStatus.Completed,
                CreatedAt = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc)
            },
            new Order
            {
                Id = 101,
                UserId = 11,
                CategoryId = 41,
                AddressId = 61,
                ProblemDescription = "Broken light",
                Status = OrderStatus.InProgress,
                CreatedAt = new DateTime(2026, 2, 15, 0, 0, 0, DateTimeKind.Utc)
            },
            new Order
            {
                Id = 102,
                UserId = 10,
                CategoryId = 40,
                AddressId = 60,
                ProblemDescription = "Old request",
                Status = OrderStatus.Cancelled,
                CreatedAt = new DateTime(2026, 3, 20, 0, 0, 0, DateTimeKind.Utc)
            },
            new Order
            {
                Id = 103,
                UserId = 10,
                CategoryId = 41,
                AddressId = 60,
                ProblemDescription = "New panel",
                Status = OrderStatus.OfferAccepted,
                CreatedAt = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        };

        database.Context.Users.AddRange(customer10, customer11, providerUser20, providerUser21);
        database.Context.UserPhones.AddRange(phones);
        database.Context.Providers.AddRange(providers);
        database.Context.Categories.AddRange(categories);
        database.Context.ProviderCategories.AddRange(providerCategories);
        database.Context.Addresses.AddRange(addresses);
        database.Context.Orders.AddRange(orders);

        await database.Context.SaveChangesAsync();
    }
}
