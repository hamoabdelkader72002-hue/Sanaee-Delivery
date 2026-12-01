using Core.Application;
using Core.Domain.Entities;
using Core.Domain.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Backend;

public sealed class Items23To26Tests
{
    [Fact]
    public async Task Model_Contains_Required_Performance_Indexes()
    {
        await using var database = await TestDatabase.CreateAsync();
        var model = database.Context.Model;

        AssertIndex<Message>(model, "IX_Messages_OrderId_SentAt");
        AssertIndex<Order>(model, "IX_Orders_Status_CreatedAt");
        AssertIndex<Payment>(model, "IX_Payments_Status_CreatedAt");
        AssertIndex<WalletTransaction>(model, "IX_WalletTransactions_WalletId_CreatedAt");
        AssertIndex<Address>(model, "UX_Addresses_UserId_Default");
        AssertIndex<UserPhone>(model, "UX_UserPhones_UserId_Default");
        AssertIndex<Offer>(model, "UX_Offers_OrderId_ProviderId_NonCancelledRejected");

        var offerIndex = model.FindEntityType(typeof(Offer))!
            .GetIndexes()
            .Single(index => index.GetDatabaseName() == "UX_Offers_OrderId_ProviderId_NonCancelledRejected");

        Assert.True(offerIndex.IsUnique);
    }

    [Fact]
    public void ApplicationServices_Registers_System_TimeProvider()
    {
        var services = new ServiceCollection()
            .AddApplicationServices();

        using var provider = services.BuildServiceProvider();

        Assert.Same(TimeProvider.System, provider.GetRequiredService<TimeProvider>());
    }

    [Fact]
    public void SystemClock_Returns_Utc_Time()
    {
        Assert.Equal(DateTimeKind.Utc, SystemClock.UtcNow.Kind);
        Assert.Equal(TimeSpan.Zero, SystemClock.UtcNowOffset.Offset);
    }

    private static void AssertIndex<TEntity>(IModel model, string databaseName)
        where TEntity : class
    {
        var entityType = model.FindEntityType(typeof(TEntity));

        Assert.NotNull(entityType);
        Assert.Contains(entityType.GetIndexes(), index => index.GetDatabaseName() == databaseName);
    }
}
