using AutoMapper;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Models;
using Core.Application.Common.Services;
using Core.Application.Features.Customers.Commands.CreateCustomer;
using Core.Application.Features.ProviderCategories.Dtos;
using Core.Application.Features.ProviderDocuments.Dtos;
using Core.Application.Features.Providers.Commands.CreateProvider;
using Core.Application.Features.UserPhones.Commands.SendPhoneOtp;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Otp;

public sealed class OtpRegistrationIntegrationTests
{
    private const string CustomerPhone = "+201234567890";
    private const string ProviderPhone = "+201098765432";

    [Fact]
    public async Task SendOtp_WhenSmsFails_DoesNotStoreUsableCode()
    {
        var cache = CreateCache();
        var sms = new FakeSmsSender { Success = false };
        var otpService = new OtpService(sms, cache);
        var handler = new SendphoneOtpCommandHandler(otpService);

        await Assert.ThrowsAsync<ExternalServiceException>(() =>
            handler.Handle(
                new SendphoneOtpCommand(CustomerPhone),
                CancellationToken.None));

        Assert.Equal(1, sms.CallCount);

        Assert.Throws<BadRequestException>(() =>
            otpService.Verify(CustomerPhone, "123456", OtpPurpose.Registration));
    }

    [Fact]
    public async Task Otp_IsBoundToPhoneAndPurpose()
    {
        var cache = CreateCache();
        var sms = new FakeSmsSender();
        var otpService = new OtpService(sms, cache);
        var handler = new SendphoneOtpCommandHandler(otpService);

        await handler.Handle(
            new SendphoneOtpCommand(CustomerPhone, OtpPurpose.Registration),
            CancellationToken.None);

        var otpCode = sms.ExtractCode();

        // نفس الرمز لا يصلح لغرض آخر.
        Assert.Throws<BadRequestException>(() =>
            otpService.Verify(CustomerPhone, otpCode, OtpPurpose.PhoneVerification));

        // ولا يصلح لرقم آخر.
        Assert.Throws<BadRequestException>(() =>
            otpService.Verify(ProviderPhone, otpCode, OtpPurpose.Registration));

        // يصلح فقط للهاتف والغرض الصحيحين.
        otpService.Verify(CustomerPhone, otpCode, OtpPurpose.Registration);
    }

    [Fact]
    public async Task CustomerRegistration_AfterVerifiedOtp_IsActiveAndHasWallet()
    {
        await using var database = await TestDatabase.CreateAsync();
        var cache = CreateCache();
        var sms = new FakeSmsSender();
        var otpService = new OtpService(sms, cache);

        var sendHandler = new SendphoneOtpCommandHandler(otpService);
        await sendHandler.Handle(
            new SendphoneOtpCommand(CustomerPhone),
            CancellationToken.None);

        var otpCode = sms.ExtractCode();
        var createHandler = new CreateCustomerCommandHandler(
            database.UnitOfWork,
            Mock.Of<IMapper>(),
            otpService,
            TestSecurity.PasswordHasher(),
            TestSecurity.Encryption(),
            TestSecurity.BlindIndex());

        var userId = await createHandler.Handle(
            new CreateCustomerCommand(
                FirstName: "Test",
                LastName: "Customer",
                Email: "otp.customer@example.com",
                Password: "Passw0rd!",
                PhoneNumber: CustomerPhone,
                OtpCode: otpCode,
                Address: null),
            CancellationToken.None);

        var user = await database.Context.Users
            .SingleAsync(u => u.UserId == userId);
        var wallet = await database.Context.Wallets
            .SingleAsync(w => w.UserId == userId);
        var phone = await database.Context.UserPhones
            .SingleAsync(p => p.UserId == userId);

        Assert.True(user.IsActive);
        Assert.True(wallet.IsActive);
        Assert.Equal(0m, wallet.Balance);
        Assert.Equal(CustomerPhone, TestSecurity.Encryption().Decrypt(phone.EncryptedPhoneNumber));

        // الرمز يُستهلك بعد نجاح التسجيل.
        Assert.Throws<BadRequestException>(() =>
            otpService.Verify(CustomerPhone, otpCode, OtpPurpose.Registration));
    }

    [Fact]
    public async Task ProviderRegistration_AfterVerifiedOtp_IsActiveAndHasWallet()
    {
        await using var database = await TestDatabase.CreateAsync();
        var cache = CreateCache();
        var sms = new FakeSmsSender();
        var otpService = new OtpService(sms, cache);

        var sendHandler = new SendphoneOtpCommandHandler(otpService);
        await sendHandler.Handle(
            new SendphoneOtpCommand(ProviderPhone),
            CancellationToken.None);

        var otpCode = sms.ExtractCode();
        var createHandler = new CreateProviderCommandHandler(
            database.UnitOfWork,
            Mock.Of<IMapper>(),
            otpService,
            TestSecurity.PasswordHasher(),
            TestSecurity.Encryption(),
            TestSecurity.BlindIndex());

        var providerId = await createHandler.Handle(
            new CreateProviderCommand(
                FirstName: "Test",
                LastName: "Provider",
                Email: "otp.provider@example.com",
                Password: "Passw0rd!",
                PhoneNumber: ProviderPhone,
                OtpCode: otpCode,
                NationalNumber: "12345678901234",
                ProviderDocuments: Array.Empty<ProviderDocumentDto>(),
                ProviderCategories: Array.Empty<ProviderCategoryDto>(),
                Address: null),
            CancellationToken.None);

        var provider = await database.Context.Providers
            .SingleAsync(p => p.ProviderId == providerId);
        var user = await database.Context.Users
            .SingleAsync(u => u.UserId == provider.UserId);
        var wallet = await database.Context.Wallets
            .SingleAsync(w => w.UserId == user.UserId);

        Assert.True(user.IsActive);
        Assert.True(wallet.IsActive);
        Assert.Equal(0m, wallet.Balance);

        Assert.Throws<BadRequestException>(() =>
            otpService.Verify(ProviderPhone, otpCode, OtpPurpose.Registration));
    }

    private static MemoryCache CreateCache()
        => new(new MemoryCacheOptions());
}
