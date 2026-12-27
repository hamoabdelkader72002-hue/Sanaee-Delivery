using System.Net;
using System.Net.Http.Json;
using Core.Application.Common.Errors;
using Core.Domain.Enums;
using Core.Domain.Time;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sanaee.Delivery.UnitTests.Contract;

namespace Sanaee.Delivery.UnitTests.Auth;

/// <summary>
/// قفل الحساب عبر HTTP: خمس محاولات فاشلة تقفل الحساب حتى لو جاءت كلمة المرور الصحيحة،
/// ثم يُفتح بعد انتهاء المدة. كل اختبار يستخدم مضيفًا مستقلًا حتى لا تتشارك حدود المعدل.
/// </summary>
public sealed class AuthLockoutContractTests
{
    private const string Password = "Passw0rd!";

    [Fact]
    public async Task RepeatedFailures_LockAccount_EvenForCorrectPassword_ThenSucceedAfterLockoutExpires()
    {
        using var factory = new ApiWebApplicationFactory();
        var (userId, email) = await AuthHttpTestHelpers.SeedCustomerAsync(factory, Password);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var failed = await client.PostAsJsonAsync("/api/auth/login", new { emailOrPhone = email, password = "Wrong-Password!" });

            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
            Assert.Equal("application/problem+json", failed.Content.Headers.ContentType?.MediaType);
            Assert.Equal(ErrorCodes.InvalidCredentials, await AuthHttpTestHelpers.ReadProblemPropertyAsync(failed, "code"));
        }

        // الحساب الآن مقفل: كلمة المرور الصحيحة تُرفض أيضًا بنفس الرسالة العامة.
        var locked = await client.PostAsJsonAsync("/api/auth/login", new { emailOrPhone = email, password = Password });
        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
        Assert.Equal(ErrorCodes.InvalidCredentials, await AuthHttpTestHelpers.ReadProblemPropertyAsync(locked, "code"));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.UserId == userId);

            Assert.Equal(0, user.FailedLoginCount);
            Assert.NotNull(user.LockoutEnd);
            Assert.True(user.LockoutEnd > SystemClock.UtcNow);

            var loginFailedCount = await db.AuditLogs.CountAsync(
                a => a.EntityId == userId && a.Action == ActionType.LoginFailed);
            Assert.Equal(5, loginFailedCount);
            Assert.Equal(1, await db.AuditLogs.CountAsync(
                a => a.EntityId == userId && a.Action == ActionType.AccountLocked));
            Assert.False(await db.AuditLogs.AnyAsync(
                a => a.EntityId == userId && a.Action == ActionType.LoginSucceeded));
        }

        // محاكاة انتهاء مدة القفل.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.UserId == userId);
            user.LockoutEnd = SystemClock.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }

        var success = await client.PostAsJsonAsync("/api/auth/login", new { emailOrPhone = email, password = Password });

        Assert.Equal(HttpStatusCode.OK, success.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(await AuthHttpTestHelpers.ReadJsonPropertyAsync(success, "accessToken")));
        Assert.False(string.IsNullOrWhiteSpace(await AuthHttpTestHelpers.ReadJsonPropertyAsync(success, "refreshToken")));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.UserId == userId);
            Assert.Null(user.LockoutEnd);
            Assert.Equal(0, user.FailedLoginCount);
            Assert.NotNull(user.LastLoginAt);
        }
    }

    [Fact]
    public async Task InactiveAccount_CorrectPassword_Returns403WithStableCode()
    {
        using var factory = new ApiWebApplicationFactory();
        var (_, email) = await AuthHttpTestHelpers.SeedCustomerAsync(factory, Password, isActive: false);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.PostAsJsonAsync("/api/auth/login", new { emailOrPhone = email, password = Password });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(ErrorCodes.AccountInactive, await AuthHttpTestHelpers.ReadProblemPropertyAsync(response, "code"));
    }
}
