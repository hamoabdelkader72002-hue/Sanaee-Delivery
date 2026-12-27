using AutoMapper;
using Core.Application.Common.Contracts;
using Core.Application.Common.Services;
using Core.Application.Features.Messages.Commands.CreateText;
using Core.Application.Features.Messages.Commands.MarkAsRead;
using Core.Application.Features.Messages.Dtos;
using Core.Application.Features.Messages.Profiles;
using Core.Application.Features.Messages.Queries.GetOrderMessages;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Events;
using Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Sanaee.Delivery.UnitTests.Infrastructure;
using System.Text.Json;

namespace Sanaee.Delivery.UnitTests.Messages;

public sealed class MessageFlowIntegrationTests
{
    [Fact]
    public async Task GetOrderMessages_ReturnsStableOrderedPages()
    {
        await using var database = await TestDatabase.CreateAsync();
        var (customer, providerUser, order) = await SeedAcceptedOrderAsync(database);

        var first = Message.CreateText(
            customer.UserId, providerUser.UserId, order.Id, "first");
        var second = Message.CreateText(
            providerUser.UserId, customer.UserId, order.Id, "second");
        var third = Message.CreateText(
            customer.UserId, providerUser.UserId, order.Id, "third");

        // أول رسالتين بنفس التوقيت لاختبار الترتيب الاحتياطي بـ Id.
        var sharedTime = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        SetSentAt(first, sharedTime);
        SetSentAt(second, sharedTime);
        SetSentAt(third, sharedTime.AddMinutes(1));

        database.Context.Messages.AddRange(first, second, third);
        await database.Context.SaveChangesAsync();

        var handler = new GetOrderMessagesQueryHandler(
            database.UnitOfWork,
            CreateMapper(),
            new TestCurrentUserService { UserIdValue = customer.UserId, Role = nameof(UserType.Customer) });

        var firstPage = await handler.Handle(
            new GetOrderMessagesQuery(order.Id, PageNumber: 1, PageSize: 2),
            CancellationToken.None);

        Assert.Equal(3, firstPage.TotalCount);
        Assert.Equal(2, firstPage.Items.Count);
        Assert.Equal(
            new[] { first.Id, second.Id },
            firstPage.Items.Select(message => message.MessageId));
        Assert.Equal(
            new[] { first.MessageKey, second.MessageKey },
            firstPage.Items.Select(message => message.MessageKey));
        Assert.Equal(order.Id, firstPage.Items[0].OrderId);

        var secondPage = await handler.Handle(
            new GetOrderMessagesQuery(order.Id, PageNumber: 2, PageSize: 2),
            CancellationToken.None);

        Assert.Single(secondPage.Items);
        Assert.Equal(third.Id, secondPage.Items[0].MessageId);
    }

    [Fact]
    public void MessageCreation_GeneratesKeyAndRaisesItInEvent()
    {
        var message = Message.CreateText(
            senderId: 2,
            RecipientId: 3,
            orderId: 1,
            content: "hello");

        Assert.NotEqual(Guid.Empty, message.MessageKey);

        var domainEvent = Assert.IsType<MessageSentDomainEvent>(
            Assert.Single(message.DomainEvents));

        Assert.Equal(message.MessageKey, domainEvent.MessageKey);
    }

    [Fact]
    public void OldMessageEventWithoutKey_DeserializesWithEmptyKey()
    {
        const string oldPayload = """
            {
              "orderId": 1,
              "senderId": 2,
              "recipientId": 3,
              "content": "old message",
              "type": 1,
              "attachmentUrl": null,
              "sentAt": "2026-01-01T10:00:00Z",
              "isSystemMessage": false
            }
            """;

        var domainEvent = JsonSerializer.Deserialize<MessageSentDomainEvent>(
            oldPayload,
            OutboxSerialization.Options);

        Assert.NotNull(domainEvent);
        Assert.Equal(Guid.Empty, domainEvent.MessageKey);
        Assert.Equal(1, domainEvent.OrderId);
    }

    [Fact]
    public async Task CreateText_ReturnsStableMessageKeyThatIsPersisted()
    {
        await using var database = await TestDatabase.CreateAsync();
        var (customer, providerUser, order) = await SeedAcceptedOrderAsync(database);

        var handler = new CreateTextCommandHandler(
            database.UnitOfWork,
            new MessageParticipantService(database.UnitOfWork),
            new TestCurrentUserService { UserIdValue = customer.UserId, Role = nameof(UserType.Customer) });

        var result = await handler.Handle(
            new CreateTextCommand(
                SenderId: customer.UserId,
                dto: new CreateTextDto
                {
                    RecipientId = providerUser.UserId,
                    OrderId = order.Id,
                    Content = "hello"
                }),
            CancellationToken.None);

        var savedMessage = await database.Context.Messages
            .SingleAsync(message => message.Id == result.Id);

        Assert.NotEqual(Guid.Empty, result.MessageKey);
        Assert.Equal(result.MessageKey, savedMessage.MessageKey);
    }

    [Fact]
    public async Task MarkAsRead_UpdatesMessagesAndBroadcastsReadStatus()
    {
        await using var database = await TestDatabase.CreateAsync();
        var (customer, providerUser, order) = await SeedAcceptedOrderAsync(database);

        var customerMessage = Message.CreateText(
            customer.UserId, providerUser.UserId, order.Id, "from customer");
        var providerMessage = Message.CreateText(
            providerUser.UserId, customer.UserId, order.Id, "from provider");

        database.Context.Messages.AddRange(customerMessage, providerMessage);
        await database.Context.SaveChangesAsync();

        var broadcaster = new FakeChatBroadcaster();
        var handler = new MarkAsReadCommandHandler(
            database.UnitOfWork,
            broadcaster,
            new TestCurrentUserService { UserIdValue = customer.UserId, Role = nameof(UserType.Customer) },
            NullLogger<MarkAsReadCommandHandler>.Instance);

        await handler.Handle(
            new MarkAsReadCommand(SenderId: customer.UserId, OrderId: order.Id),
            CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var messages = await database.Context.Messages
            .OrderBy(message => message.Id)
            .ToListAsync();

        var readCustomerMessage = messages.Single(message => message.Id == customerMessage.Id);
        var unreadProviderMessage = messages.Single(message => message.Id == providerMessage.Id);

        Assert.NotNull(readCustomerMessage.ReadAt);
        Assert.Null(unreadProviderMessage.ReadAt);

        Assert.Equal(1, broadcaster.CallCount);
        Assert.Equal(order.Id, broadcaster.OrderId);
        Assert.Equal(customer.UserId, broadcaster.SenderId);
        Assert.Equal(new[] { customerMessage.Id }, broadcaster.MessageIds);
        Assert.Equal(new[] { customerMessage.MessageKey }, broadcaster.MessageKeys);
        Assert.Equal(readCustomerMessage.ReadAt, broadcaster.ReadAt);
    }

    private static IMapper CreateMapper()
    {
        var configuration = new MapperConfiguration(
            cfg => cfg.AddProfile<MessageMappingProfile>(),
            NullLoggerFactory.Instance);

        return configuration.CreateMapper();
    }

    private static void SetSentAt(Message message, DateTime sentAt)
    {
        typeof(Message)
            .GetProperty(nameof(Message.SentAt))!
            .SetValue(message, sentAt);
    }

    private static async Task<(User Customer, User ProviderUser, Order Order)> SeedAcceptedOrderAsync(
        TestDatabase database)
    {
        var customer = new User
        {
            UserId = 2,
            FirstName = "Test",
            LastName = "Customer",
            Email = "chat.customer@example.com",
            HashedPassword = "not-used",
            Type = UserType.Customer,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var providerUser = new User
        {
            UserId = 3,
            FirstName = "Test",
            LastName = "Provider",
            Email = "chat.provider@example.com",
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

        database.Context.Users.AddRange(customer, providerUser);
        database.Context.Providers.Add(provider);
        database.Context.Categories.Add(category);
        database.Context.Addresses.Add(address);
        await database.Context.SaveChangesAsync();

        var order = new Order
        {
            UserId = customer.UserId,
            CategoryId = category.CategoryId,
            AddressId = address.AddressId,
            ProblemDescription = "طلب اختبار للمحادثة",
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

        return (customer, providerUser, order);
    }

    private sealed class FakeChatBroadcaster : IChatBroadcaster
    {
        public int CallCount { get; private set; }
        public int OrderId { get; private set; }
        public int SenderId { get; private set; }
        public IReadOnlyList<int> MessageIds { get; private set; } = Array.Empty<int>();
        public IReadOnlyList<Guid> MessageKeys { get; private set; } = Array.Empty<Guid>();
        public DateTime ReadAt { get; private set; }

        public Task MessagesReadAsync(
            int orderId,
            int senderId,
            IReadOnlyList<int> messageIds,
            IReadOnlyList<Guid> messageKeys,
            DateTime readAt,
            CancellationToken cts)
        {
            CallCount++;
            OrderId = orderId;
            SenderId = senderId;
            MessageIds = messageIds;
            MessageKeys = messageKeys;
            ReadAt = readAt;

            return Task.CompletedTask;
        }
    }
}
