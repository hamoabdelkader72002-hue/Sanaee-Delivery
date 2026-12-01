using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Concurrency;

public sealed class ConcurrencyTokenTests
{
    [Theory]
    [InlineData(typeof(Order))]
    [InlineData(typeof(OrderAmendment))]
    [InlineData(typeof(Payment))]
    [InlineData(typeof(Wallet))]
    public async Task Entity_HasRowVersionConfiguredAsConcurrencyToken(Type entityType)
    {
        await using var database = await TestDatabase.CreateAsync();

        var metadata = database.Context.Model.FindEntityType(entityType);
        var rowVersion = metadata?.FindProperty("RowVersion");

        Assert.NotNull(rowVersion);
        Assert.True(rowVersion.IsConcurrencyToken);
    }
}
