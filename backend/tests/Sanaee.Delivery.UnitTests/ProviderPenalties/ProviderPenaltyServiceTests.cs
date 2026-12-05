using Core.Domain.Entities;
using Core.Domain.Enums;
using Infrastructure.Persistence.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.ProviderPenalties;

public sealed class ProviderPenaltyServiceTests
{
    [Fact]
    public async Task Cancellation_RecordsPenaltyAndDeductsFeeOnce()
    {
        await using var database = await TestDatabase.CreateAsync();
        await SeedCancellationDataAsync(database);

        var configuration = new TestConfiguration(new Dictionary<string, string?>
        {
            ["ProviderPenalties:CancellationFee"] = "25"
        });

        var service = new ProviderPenaltyService(database.UnitOfWork, configuration);

        await service.ApplyPenaltyForCancellationAsync(
            ProviderId: 901,
            OrderId: 905,
            ReasonId: 1);

        // إعادة المحاولة بنفس الطلب لا تُطبّق خصمًا ثانيًا.
        await service.ApplyPenaltyForCancellationAsync(
            ProviderId: 901,
            OrderId: 905,
            ReasonId: 1);

        database.Context.ChangeTracker.Clear();

        var wallet = await database.Context.Wallets
            .SingleAsync(w => w.UserId == 900);

        var transactions = await database.Context.WalletTransactions
            .Where(t => t.WalletId == wallet.WalletId)
            .ToListAsync();

        var audits = await database.Context.AuditLogs
            .Where(log =>
                log.EntityName == EntityName.ProviderPenalty &&
                log.EntityId == 905)
            .ToListAsync();

        Assert.Equal(75m, wallet.Balance);
        Assert.Single(transactions);
        Assert.Equal(TransactionType.ProviderPenalty, transactions[0].Type);
        Assert.Equal(25m, transactions[0].Amount);
        Assert.Single(audits);
        Assert.Equal(ActionType.ProviderPenalized, audits[0].Action);
    }

    private static async Task SeedCancellationDataAsync(TestDatabase database)
    {
        var customer = new User
        {
            UserId = 902,
            FirstName = "Customer",
            LastName = "Test",
            Email = "penalty.customer@example.com",
            HashedPassword = "not-used",
            Type = UserType.Customer,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var providerUser = new User
        {
            UserId = 900,
            FirstName = "Provider",
            LastName = "Test",
            Email = "penalty.provider@example.com",
            HashedPassword = "not-used",
            Type = UserType.Provider,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var provider = new Provider
        {
            ProviderId = 901,
            UserId = providerUser.UserId,
            EncryptedNationalNumber = "90000000000001",
            IsAvailable = true
        };

        var wallet = new Wallet(providerUser.UserId);
        wallet.Deposit(100m);

        var category = new Category
        {
            CategoryId = 903,
            Name = "Penalty Test",
            IsActive = true
        };

        var address = new Address
        {
            AddressId = 904,
            UserId = customer.UserId,
            Title = "Home",
            City = "Cairo",
            Region = "Nasr City",
            Street = "Street 1",
            BuildingNumber = "1"
        };

        var order = new Order
        {
            Id = 905,
            UserId = customer.UserId,
            CategoryId = category.CategoryId,
            AddressId = address.AddressId,
            ProblemDescription = "Penalty test order",
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        database.Context.Users.AddRange(customer, providerUser);
        database.Context.Providers.Add(provider);
        database.Context.Wallets.Add(wallet);
        database.Context.Categories.Add(category);
        database.Context.Addresses.Add(address);
        database.Context.Orders.Add(order);

        await database.Context.SaveChangesAsync();
    }

    private sealed class TestConfiguration : IConfiguration
    {
        private readonly Dictionary<string, string?> _values;

        public TestConfiguration(Dictionary<string, string?> values)
        {
            _values = values;
        }

        public string? this[string key]
        {
            get => _values.GetValueOrDefault(key);
            set => _values[key] = value;
        }

        public IEnumerable<IConfigurationSection> GetChildren()
            => Array.Empty<IConfigurationSection>();

        public IChangeToken GetReloadToken() => null!;

        public IConfigurationSection GetSection(string key)
            => throw new NotSupportedException();
    }
}
