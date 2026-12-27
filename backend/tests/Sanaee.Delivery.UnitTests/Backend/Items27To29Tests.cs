using AutoMapper;
using Core.Application.Common.Contracts;
using Core.Application.Common.Errors;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Models;
using Core.Application.Common.Services;
using Core.Application.Features.Addresses.Commands.DeleteAddress;
using Core.Application.Features.Addresses.Profiles;
using Core.Application.Features.Addresses.Queries.GetUserAddresses;
using Core.Application.Features.Categories.Commands.CreateCategory;
using Core.Application.Features.Customers.Commands.CreateCustomer;
using Core.Application.Features.Payments.Queries.GetAllPaymentsByAdmin;
using Core.Application.Features.Payments.Queries.GetFinancialReconciliation;
using Core.Application.Features.ProviderCategories.Dtos;
using Core.Application.Features.ProviderDocuments.Dtos;
using Core.Application.Features.Providers.Commands.CreateProvider;
using Core.Application.Features.UserPhones.Commands.DeleteUserPhone;
using Core.Application.Features.UserPhones.Profiles;
using Core.Application.Features.UserPhones.Queries.GetDefaultPhone;
using Core.Application.Features.Wallets.Dtos;
using Core.Application.Features.Wallets.Queries.GetAllWalletsForAdmin;
using Core.Application.Resources;
using Core.Domain.Common;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Exceptions;
using Core.Domain.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Backend;

public sealed class Items27To29Tests
{
    [Fact]
    public void Money_Rounds_Using_AwayFromZero_WithTwoDecimals()
    {
        Assert.Equal(10.01m, Money.Round(10.005m));
        Assert.Equal(-10.01m, Money.Round(-10.005m));
        Assert.Equal(0.01m, Money.From(0.005m).Amount);
    }

    [Fact]
    public void ArabicErrorResources_AreLoaded_And_CarryStableCodes()
    {
        Assert.Contains("حساب", ErrorMessages.ForbiddenAccountInactive);

        var exception = new ForbiddenAccessException();

        Assert.Equal(ErrorCodes.AccountInactive, exception.Code);
        Assert.Equal(ErrorMessages.ForbiddenAccountInactive, exception.Message);
    }

    [Fact]
    public void ArabicUserResources_AreLoaded_And_Formatted()
    {
        Assert.Equal("عرض جديد", UserMessages.OfferCreatedTitle);
        Assert.Equal("تم قبول العرض", UserMessages.OfferAcceptedTitle);
        Assert.Equal("قدّم الفني عرضًا للطلب #42.", UserMessages.OfferCreatedMessage(42));
        Assert.Equal("قام العميل بقبول العرض #7.", UserMessages.OfferAcceptedMessage(7));
        Assert.Contains("#15", UserMessages.OrderCancelledByCustomerMessage(15));
        Assert.Contains("الإدارة", UserMessages.OrderCancelledByAdminMessage(16));
        Assert.Contains("اعتذر المزوّد", UserMessages.ProviderCancellationMessage(17));

        AssertArabic(UserMessages.CategoryCreated);
        AssertArabic(UserMessages.InternalWalletReference);
        AssertArabic(UserMessages.NewMessageTitle);

        static void AssertArabic(string value)
            => Assert.Equal(
                value,
                new string(value.Where(character => !char.IsAsciiLetter(character)).ToArray()));
    }

    [Fact]
    public void OrderLifecycle_Updates_UpdatedAt()
    {
        var started = new Order
        {
            Id = 1,
            Status = OrderStatus.OfferAccepted
        };

        started.StartWork();

        Assert.Equal(OrderStatus.InProgress, started.Status);
        Assert.NotNull(started.UpdatedAt);

        started.Complete();

        Assert.Equal(OrderStatus.Completed, started.Status);
        Assert.NotNull(started.UpdatedAt);

        var cancelled = new Order
        {
            Id = 2,
            Status = OrderStatus.Pending,
            UserId = 10
        };

        cancelled.CancelByCustomer(3);

        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.NotNull(cancelled.UpdatedAt);
    }

    [Fact]
    public void OfferCreate_Rejects_NegativeMaterialCost()
    {
        var order = new Order { Id = 5, Status = OrderStatus.Pending };

        Assert.Throws<DomainException>(() => Offer.Create(
            order,
            providerId: 1,
            laborCost: 100m,
            materialCost: -1m,
            notes: null,
            arrivalTime: SystemClock.UtcNow.AddHours(1)));
    }

    [Fact]
    public async Task DeleteDefaultAddress_ReassignsAlternative_AndSoftDeletesOld()
    {
        await using var database = await TestDatabase.CreateAsync();
        await DropIndexAsync(database, "UX_Addresses_UserId_Default");

        var user = CreateUser(901, UserType.Customer);
        var defaultAddress = CreateAddress(user.UserId, "الافتراضي", true);
        var otherAddress = CreateAddress(user.UserId, "البديل", false);

        database.Context.Users.Add(user);
        database.Context.Addresses.AddRange(defaultAddress, otherAddress);
        await database.Context.SaveChangesAsync();

        var handler = new DeleteAddressCommandHandler(database.UnitOfWork, new TestCurrentUserService { UserIdValue = user.UserId, Role = nameof(UserType.Customer) });
        await handler.Handle(new DeleteAddressCommand(defaultAddress.AddressId), CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var replacement = await database.Context.Addresses
            .SingleAsync(a => a.AddressId == otherAddress.AddressId);
        var deleted = await database.Context.Addresses
            .IgnoreQueryFilters()
            .SingleAsync(a => a.AddressId == defaultAddress.AddressId);

        Assert.True(replacement.IsDefault);
        Assert.True(deleted.IsDeleted);
    }

    [Fact]
    public async Task DeleteDefaultPhone_ReassignsAlternative_AndDeletesOld()
    {
        await using var database = await TestDatabase.CreateAsync();
        await DropIndexAsync(database, "UX_UserPhones_UserId_Default");

        var user = CreateUser(902, UserType.Customer);
        var defaultPhone = new UserPhone
        {
            UserId = user.UserId,
            EncryptedPhoneNumber = TestSecurity.Encryption().Encrypt("+201000000001"),
            PhoneNumberHash = TestSecurity.BlindIndex().Compute("+201000000001"),
            PhoneNumberLast4 = "0001",
            IsDefault = true
        };
        var otherPhone = new UserPhone
        {
            UserId = user.UserId,
            EncryptedPhoneNumber = TestSecurity.Encryption().Encrypt("+201000000002"),
            PhoneNumberHash = TestSecurity.BlindIndex().Compute("+201000000002"),
            PhoneNumberLast4 = "0002",
            IsDefault = false
        };

        database.Context.Users.Add(user);
        database.Context.UserPhones.AddRange(defaultPhone, otherPhone);
        await database.Context.SaveChangesAsync();

        var handler = new DeleteUserPhoneCommandHandler(database.UnitOfWork, new TestCurrentUserService { UserIdValue = user.UserId, Role = nameof(UserType.Customer) });
        await handler.Handle(
            new DeleteUserPhoneCommand(defaultPhone.PhoneId),
            CancellationToken.None);

        database.Context.ChangeTracker.Clear();

        var replacement = await database.Context.UserPhones
            .SingleAsync(p => p.PhoneId == otherPhone.PhoneId);

        Assert.True(replacement.IsDefault);
        Assert.False(await database.Context.UserPhones
            .AnyAsync(p => p.PhoneId == defaultPhone.PhoneId));
    }

    [Fact]
    public async Task CreateCategory_WithDuplicateName_ReturnsConflictCode()
    {
        await using var database = await TestDatabase.CreateAsync();

        database.Context.Categories.Add(new Category
        {
            Name = "سباكة",
            IsActive = true
        });
        await database.Context.SaveChangesAsync();

        var handler = new CreateCategoryCommandHandler(database.UnitOfWork, new TestCurrentUserService { UserIdValue = 1, Role = nameof(UserType.Admin) });

        var exception = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new CreateCategoryCommand("  سباكة  ", null, null, null),
            CancellationToken.None));

        Assert.Equal(ErrorCodes.CategoryNameAlreadyExists, exception.Code);
    }

    [Fact]
    public async Task CreateCustomer_WithDuplicateEmail_ReturnsConflictBeforeOtp()
    {
        await using var database = await TestDatabase.CreateAsync();

        database.Context.Users.Add(CreateUser(903, UserType.Customer, "duplicate@example.com"));
        await database.Context.SaveChangesAsync();

        var handler = new CreateCustomerCommandHandler(
            database.UnitOfWork,
            Mock.Of<IMapper>(),
            Mock.Of<IOtpService>(),
            TestSecurity.PasswordHasher(),
            TestSecurity.Encryption(),
            TestSecurity.BlindIndex());

        var exception = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new CreateCustomerCommand(
                FirstName: "New",
                LastName: "Customer",
                Email: "DUPLICATE@example.com",
                Password: "Passw0rd!",
                PhoneNumber: "01000000009",
                OtpCode: "123456"),
            CancellationToken.None));

        Assert.Equal(ErrorCodes.EmailAlreadyExists, exception.Code);
    }

    [Fact]
    public async Task CreateProvider_WithDuplicateEmail_ReturnsConflictBeforeOtp()
    {
        await using var database = await TestDatabase.CreateAsync();

        database.Context.Users.Add(CreateUser(904, UserType.Customer, "provider.duplicate@example.com"));
        await database.Context.SaveChangesAsync();

        var handler = new CreateProviderCommandHandler(
            database.UnitOfWork,
            Mock.Of<IMapper>(),
            Mock.Of<IOtpService>(),
            TestSecurity.PasswordHasher(),
            TestSecurity.Encryption(),
            TestSecurity.BlindIndex());

        var exception = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new CreateProviderCommand(
                FirstName: "New",
                LastName: "Provider",
                Email: "provider.duplicate@example.com",
                Password: "Passw0rd!",
                PhoneNumber: "01000000010",
                OtpCode: "123456",
                NationalNumber: "12345678901234",
                ProviderDocuments: Array.Empty<ProviderDocumentDto>(),
                ProviderCategories: Array.Empty<ProviderCategoryDto>()),
            CancellationToken.None));

        Assert.Equal(ErrorCodes.EmailAlreadyExists, exception.Code);
    }

    [Fact]
    public async Task EmptyAddressAndPhoneLists_ReturnOkStyleEmptyData()
    {
        await using var database = await TestDatabase.CreateAsync();
        var mapper = CreateMapper();

        var addressesHandler = new GetUserAddressesQueryHandler(database.UnitOfWork, mapper, new TestCurrentUserService { UserIdValue = 9999, Role = nameof(UserType.Customer) });
        var phonesHandler = new GetDefaultPhoneQueryHandler(database.UnitOfWork, mapper, TestSecurity.Encryption(), new TestCurrentUserService { UserIdValue = 9999, Role = nameof(UserType.Customer) });

        var addresses = await addressesHandler.Handle(
            new GetUserAddressesQuery(9999),
            CancellationToken.None);
        var phone = await phonesHandler.Handle(
            new GetDefaultPhoneQuery(9999),
            CancellationToken.None);

        Assert.Empty(addresses);
        Assert.Null(phone);
    }

    [Fact]
    public async Task FinancialReconciliation_ExposesNegativeProviderBalance()
    {
        await using var database = await TestDatabase.CreateAsync();

        var provider = CreateUser(905, UserType.Provider);
        database.Context.Users.Add(provider);
        await database.Context.SaveChangesAsync();

        var wallet = new Wallet(provider.UserId);
        wallet.Deposit(100m);
        wallet.WithdrawForPlatform(150m);
        database.Context.Wallets.Add(wallet);
        await database.Context.SaveChangesAsync();

        var payment = new Payment(
            amount: 100m,
            method: PaymentMethod.CreditCard,
            type: PaymentType.WalletTopUp,
            userId: provider.UserId);
        payment.MarkAsSuccess("reconciliation-test");
        database.Context.Payments.Add(payment);
        await database.Context.SaveChangesAsync();

        var handler = new GetFinancialReconciliationQueryHandler(database.UnitOfWork);
        var result = await handler.Handle(new GetFinancialReconciliationQuery(), CancellationToken.None);

        Assert.Equal(1, result.TotalPayments);
        Assert.Equal(100m, result.SuccessfulPaymentAmount);
        Assert.Equal(1, result.TotalWallets);
        Assert.Equal(-50m, result.TotalWalletBalance);
        Assert.Equal(1, result.NegativeProviderWallets);
        Assert.Equal(-50m, result.NegativeProviderBalance);
        Assert.Contains("سالب", result.NegativeBalancePolicy);
    }

    [Fact]
    public async Task PaymentAdminQuery_FiltersByTypeAndStatus()
    {
        await using var database = await TestDatabase.CreateAsync();

        var user = CreateUser(906, UserType.Customer);
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();

        var successfulTopUp = new Payment(
            50m, PaymentMethod.CreditCard, PaymentType.WalletTopUp, user.UserId);
        successfulTopUp.MarkAsSuccess("filter-test");

        var pendingSubscription = new Payment(
            25m, PaymentMethod.CreditCard, PaymentType.SubscriptionFee, user.UserId);

        database.Context.Payments.AddRange(successfulTopUp, pendingSubscription);
        await database.Context.SaveChangesAsync();

        var handler = new GetAllPaymentsByAdminQueryHandler(database.UnitOfWork);
        var result = await handler.Handle(
            new GetAllPaymentsByAdminQuery(
                Type: PaymentType.WalletTopUp,
                Status: PaymentStatus.Success),
            CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(PaymentType.WalletTopUp, result.Items[0].Type);
        Assert.Equal(PaymentStatus.Success, result.Items[0].Status);
    }

    [Fact]
    public async Task WalletAdminQuery_FiltersByOwnerTypeAndStatus()
    {
        await using var database = await TestDatabase.CreateAsync();

        var customer = CreateUser(907, UserType.Customer);
        var provider = CreateUser(908, UserType.Provider);

        var customerWallet = new Wallet(customer.UserId);
        var providerWallet = new Wallet(provider.UserId);
        providerWallet.Freeze();

        database.Context.Users.AddRange(customer, provider);
        database.Context.Wallets.AddRange(customerWallet, providerWallet);
        await database.Context.SaveChangesAsync();

        var handler = new GetAllWalletsForAdminQueryHandler(database.UnitOfWork, new TestCurrentUserService { UserIdValue = 1, Role = nameof(UserType.Admin) });
        var result = await handler.Handle(
            new GetAllWalletsForAdminQuery(
                IsActive: false,
                UserType: UserType.Provider),
            CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(provider.UserId, result.Items[0].UserId);
    }

    private static User CreateUser(int id, UserType type, string? email = null)
        => new()
        {
            UserId = id,
            FirstName = "Test",
            LastName = type.ToString(),
            Email = email ?? $"user{id}@example.com",
            HashedPassword = "not-used",
            Type = type,
            IsActive = true,
            CreatedAt = SystemClock.UtcNow
        };

    private static Address CreateAddress(int userId, string title, bool isDefault)
        => new()
        {
            UserId = userId,
            Title = title,
            City = "القاهرة",
            Region = "مدينة نصر",
            Street = "شارع الاختبار",
            IsDefault = isDefault
        };

    private static IMapper CreateMapper()
        => new MapperConfiguration(config =>
        {
            config.AddProfile<AddressMappingProfile>();
            config.AddProfile<UserPhonesMappingProfile>();
        }, NullLoggerFactory.Instance).CreateMapper();

    private static async Task DropIndexAsync(TestDatabase database, string indexName)
    {
#pragma warning disable EF1003 // اسم الفهرس ثابت في الاختبار وليس مدخلًا من المستخدم.
        await database.Context.Database.ExecuteSqlRawAsync(
            "DROP INDEX IF EXISTS \"" + indexName + "\";");
#pragma warning restore EF1003
    }
}
