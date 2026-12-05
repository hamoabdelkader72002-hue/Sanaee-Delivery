using Core.Application.Common.Models;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Infrastructure.Persistence.Outbox;
using Infrastructure.Persistence.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Notifications;

public sealed class NotificationOutboxTests
{
    [Fact]
    public async Task SendPushAsync_PersistsNotificationInDatabaseOutbox()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = new NotificationService(
            database.UnitOfWork,
            NullLogger<NotificationService>.Instance);

        await service.SendPushAsync(25, "عنوان الإشعار", "نص الإشعار");

        var stored = await database.Context.NotificationOutboxMessages.SingleAsync();

        Assert.Equal(25, stored.UserId);
        Assert.Equal("عنوان الإشعار", stored.Title);
        Assert.Equal("نص الإشعار", stored.Message);
        Assert.Null(stored.ProcessedAtUtc);
        Assert.Null(stored.NextAttemptAtUtc);
        Assert.Equal(0, stored.AttemptCount);
        Assert.False(stored.IsDeadLettered);
        Assert.NotEqual(default, stored.CreatedAtUtc);
    }

    [Fact]
    public async Task SendPushAsync_WithEmptyMessage_DoesNotCreateOutboxRow()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = new NotificationService(
            database.UnitOfWork,
            NullLogger<NotificationService>.Instance);

        await service.SendPushAsync(25, "عنوان", "   ");

        Assert.Equal(0, await database.Context.NotificationOutboxMessages.CountAsync());
    }

    [Fact]
    public async Task DeliverAsync_InLogMode_ReturnsSuccessSoOutboxDoesNotRetryForever()
    {
        await using var database = await TestDatabase.CreateAsync();

        database.Context.Users.Add(new User
        {
            UserId = 25,
            FirstName = "Test",
            LastName = "User",
            Email = "notification@example.com",
            HashedPassword = "not-used",
            Type = UserType.Customer,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        await database.Context.SaveChangesAsync();

        var configuration = new Mock<IConfiguration>();
        configuration.SetupGet(config => config["Notifications:Provider"]).Returns("log");
        configuration.SetupGet(config => config["Notifications:LogMessageBody"]).Returns("false");

        var delivery = new NotificationDeliveryService(
            database.UnitOfWork,
            configuration.Object,
            NullLogger<NotificationDeliveryService>.Instance,
            TestSecurity.Encryption());

        var delivered = await delivery.DeliverAsync(
            new NotificationMessage(25, "عنوان", "نص"),
            CancellationToken.None);

        Assert.True(delivered);
    }

    [Fact]
    public async Task DeliverAsync_WhenUserDoesNotExist_ReturnsFailureForRetry()
    {
        await using var database = await TestDatabase.CreateAsync();

        var configuration = new Mock<IConfiguration>();
        configuration.SetupGet(config => config["Notifications:Provider"]).Returns("log");

        var delivery = new NotificationDeliveryService(
            database.UnitOfWork,
            configuration.Object,
            NullLogger<NotificationDeliveryService>.Instance,
            TestSecurity.Encryption());

        var delivered = await delivery.DeliverAsync(
            new NotificationMessage(9999, "عنوان", "نص"),
            CancellationToken.None);

        Assert.False(delivered);
    }
}
