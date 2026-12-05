using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Payments;

public sealed class TestDatabaseSmokeTests
{
    [Fact]
    public async Task CanCreateSqliteDatabaseAndSaveWallet()
    {
        await using var database = await TestDatabase.CreateAsync();

        var user = new User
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

        database.Context.Users.Add(user);
        database.Context.Wallets.Add(new Wallet(user.UserId));

        await database.Context.SaveChangesAsync();

        var wallet = await database.Context.Wallets.SingleAsync(w => w.UserId == 2);
        Assert.Equal(0m, wallet.Balance);
    }
}
