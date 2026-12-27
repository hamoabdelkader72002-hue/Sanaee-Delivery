using Core.Application.Common.Exceptions;
using Core.Application.Common.Models;
using Core.Application.Common.Services;
using Microsoft.Extensions.Caching.Memory;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Otp;

public sealed class OtpThrottleTests
{
    private const string Phone = "+201234567890";
    private const string OtherPhone = "+201098765432";

    [Fact]
    public async Task SecondSendWithinCooldown_IsRejected_AndNoSmsIsSent()
    {
        var cache = CreateCache();
        var sms = new FakeSmsSender();
        var service = new OtpService(sms, cache);

        await service.SendAsync(Phone, OtpPurpose.Registration, CancellationToken.None);

        var exception = await Assert.ThrowsAsync<TooManyRequestsException>(() =>
            service.SendAsync(Phone, OtpPurpose.Registration, CancellationToken.None));

        Assert.Equal("RATE_LIMITED", exception.Code);
        Assert.Equal(1, sms.CallCount);
    }

    [Fact]
    public async Task Send_ForDifferentPhone_IsNotAffectedByCooldown()
    {
        var cache = CreateCache();
        var sms = new FakeSmsSender();
        var service = new OtpService(sms, cache);

        await service.SendAsync(Phone, OtpPurpose.Registration, CancellationToken.None);
        await service.SendAsync(OtherPhone, OtpPurpose.Registration, CancellationToken.None);

        Assert.Equal(2, sms.CallCount);
    }

    [Fact]
    public async Task Send_AfterCooldownExpires_IsAllowedAgain()
    {
        var cache = CreateCache();
        var sms = new FakeSmsSender();
        var service = new OtpService(sms, cache);

        await service.SendAsync(Phone, OtpPurpose.Registration, CancellationToken.None);

        // محاكاة انتهاء مهلة الـ 60 ثانية.
        cache.Remove($"OTP:cooldown:{Phone}");

        await service.SendAsync(Phone, OtpPurpose.Registration, CancellationToken.None);

        Assert.Equal(2, sms.CallCount);
    }

    [Fact]
    public async Task Send_WhenHourlyQuotaIsReached_IsRejected_WithoutSendingSms()
    {
        var cache = CreateCache();
        var sms = new FakeSmsSender();
        var service = new OtpService(sms, cache);

        var recentSends = new Queue<DateTime>();
        var now = Core.Domain.Time.SystemClock.UtcNow;
        for (var i = 0; i < 5; i++)
            recentSends.Enqueue(now.AddMinutes(-i));

        cache.Set($"OTP:quota:{Phone}", recentSends, TimeSpan.FromHours(1));

        var exception = await Assert.ThrowsAsync<TooManyRequestsException>(() =>
            service.SendAsync(Phone, OtpPurpose.Registration, CancellationToken.None));

        Assert.Equal("RATE_LIMITED", exception.Code);
        Assert.Equal(0, sms.CallCount);
    }

    [Fact]
    public async Task Send_WhenHourlyQuotaIsReached_AllowsOtherPhones()
    {
        var cache = CreateCache();
        var sms = new FakeSmsSender();
        var service = new OtpService(sms, cache);

        var recentSends = new Queue<DateTime>();
        var now = Core.Domain.Time.SystemClock.UtcNow;
        for (var i = 0; i < 5; i++)
            recentSends.Enqueue(now.AddMinutes(-i));

        cache.Set($"OTP:quota:{Phone}", recentSends, TimeSpan.FromHours(1));

        await service.SendAsync(OtherPhone, OtpPurpose.Registration, CancellationToken.None);

        Assert.Equal(1, sms.CallCount);
    }

    [Fact]
    public async Task Send_WhenSmsFails_DoesNotStartCooldown()
    {
        var cache = CreateCache();
        var sms = new FakeSmsSender { Success = false };
        var service = new OtpService(sms, cache);

        await Assert.ThrowsAsync<ExternalServiceException>(() =>
            service.SendAsync(Phone, OtpPurpose.Registration, CancellationToken.None));

        sms.Success = true;
        await service.SendAsync(Phone, OtpPurpose.Registration, CancellationToken.None);

        Assert.Equal(2, sms.CallCount);
    }

    private static MemoryCache CreateCache() => new(new MemoryCacheOptions());
}
