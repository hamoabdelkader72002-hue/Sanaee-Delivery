using AutoMapper;
using Core.Application.Common.Contracts;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Application.Common.Utilities;
using Core.Application.Features.Customers.Commands.CreateCustomer;
using Core.Application.Features.UserPhones.Commands.SendPhoneOtp;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.UserPhones;

public sealed class PhoneNumberUniquenessTests
{
    [Theory]
    [InlineData("+201271161548", "+201271161548")]
    [InlineData("01271161548", "+201271161548")]
    [InlineData("201271161548", "+201271161548")]
    [InlineData("00201271161548", "+201271161548")]
    [InlineData("+20 127 116 1548", "+201271161548")]
    public void Normalize_ProducesE164(string input, string expected)
    {
        Assert.Equal(expected, PhoneNumberNormalizer.Normalize(input));
    }

    [Fact]
    public async Task CustomerRegistration_WithLocalPhone_StoresNormalizedE164()
    {
        await using var database = await TestDatabase.CreateAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var sms = new FakeSmsSender();
        var otpService = new OtpService(sms, cache);

        var sendHandler = new SendphoneOtpCommandHandler(otpService);
        await sendHandler.Handle(
            new SendphoneOtpCommand("01271161548"),
            CancellationToken.None);

        Assert.Equal("+201271161548", sms.LastPhoneNumber);

        var createHandler = new CreateCustomerCommandHandler(
            database.UnitOfWork,
            Mock.Of<IMapper>(),
            otpService,
            TestSecurity.PasswordHasher(),
            TestSecurity.Encryption(),
            TestSecurity.BlindIndex());

        var userId = await createHandler.Handle(
            new CreateCustomerCommand(
                FirstName: "Phone",
                LastName: "Test",
                Email: "local.phone@example.com",
                Password: "Passw0rd!",
                PhoneNumber: "01271161548",
                OtpCode: sms.ExtractCode(),
                Address: null),
            CancellationToken.None);

        var storedPhone = await database.Context.UserPhones
            .SingleAsync(phone => phone.UserId == userId);

        Assert.Equal("+201271161548", TestSecurity.Encryption().Decrypt(storedPhone.EncryptedPhoneNumber));
    }

    [Fact]
    public async Task CustomerRegistration_WithExistingPhone_ReturnsConflictBeforeOtp()
    {
        await using var database = await TestDatabase.CreateAsync();

        var existingUser = new User
        {
            UserId = 800,
            FirstName = "Existing",
            LastName = "Customer",
            Email = "existing.phone@example.com",
            HashedPassword = "not-used",
            Type = UserType.Customer,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        database.Context.Users.Add(existingUser);
        database.Context.UserPhones.Add(new UserPhone
        {
            UserId = existingUser.UserId,
            EncryptedPhoneNumber = TestSecurity.Encryption().Encrypt("+201271161548"),
            PhoneNumberHash = TestSecurity.BlindIndex().Compute("+201271161548"),
            PhoneNumberLast4 = "1548",
            IsDefault = true
        });
        await database.Context.SaveChangesAsync();

        var handler = new CreateCustomerCommandHandler(
            database.UnitOfWork,
            Mock.Of<IMapper>(),
            Mock.Of<IOtpService>(),
            TestSecurity.PasswordHasher(),
            TestSecurity.Encryption(),
            TestSecurity.BlindIndex());

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new CreateCustomerCommand(
                FirstName: "New",
                LastName: "Customer",
                Email: "new.phone@example.com",
                Password: "Passw0rd!",
                PhoneNumber: "01271161548",
                OtpCode: "123456",
                Address: null),
            CancellationToken.None));
    }
}
