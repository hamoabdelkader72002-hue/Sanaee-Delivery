using System.Net;
using System.Net.Http.Json;
using Core.Domain.Time;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sanaee.Delivery.UnitTests.Contract;

namespace Sanaee.Delivery.UnitTests.Auth;

/// <summary>
/// إبطال الـ Access Token فورًا (وليس بعد انتهاء صلاحيته) عند الخروج/تغيير كلمة المرور/
/// تدوير الجلسة/إعادة الاستخدام/تعطيل الحساب/قفله — عبر claims ‏stamp وsid وفحص قاعدة البيانات.
/// كل اختبار يستخدم مضيفًا مستقلًا حتى لا تتشارك حدود المعدل.
/// </summary>
public sealed class TokenRevocationContractTests
{
    private const string Password = "Passw0rd!";
    private const string NewPassword = "NewPassw0rd!";

    [Fact]
    public async Task Logout_InvalidatesAccessTokenImmediately()
    {
        using var factory = new ApiWebApplicationFactory();
        var (_, email) = await AuthHttpTestHelpers.SeedCustomerAsync(factory, Password);
        var (access, refresh) = await LoginAsync(factory, email, Password);

        await AssertAddressesOkAsync(factory, access);

        using (var client = factory.CreateClientWithToken(access))
        {
            var logout = await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = refresh });
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        }

        await AssertAddressesUnauthorizedAsync(factory, access);
    }

    [Fact]
    public async Task ChangePassword_InvalidatesOldAccessTokenImmediately_AndNewPasswordWorks()
    {
        using var factory = new ApiWebApplicationFactory();
        var (_, email) = await AuthHttpTestHelpers.SeedCustomerAsync(factory, Password);
        var (access, _) = await LoginAsync(factory, email, Password);

        await AssertAddressesOkAsync(factory, access);

        using (var client = factory.CreateClientWithToken(access))
        {
            var change = await client.PostAsJsonAsync(
                "/api/auth/change-password",
                new { oldPassword = Password, newPassword = NewPassword });
            Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        }

        await AssertAddressesUnauthorizedAsync(factory, access);

        // كلمة المرور الجديدة تعمل، والقديمة لا.
        await AssertLoginFailsAsync(factory, email, Password);
        await LoginAsync(factory, email, NewPassword);
    }

    [Fact]
    public async Task RefreshRotation_InvalidatesOldAccessToken_AndNewAccessTokenWorks()
    {
        using var factory = new ApiWebApplicationFactory();
        var (_, email) = await AuthHttpTestHelpers.SeedCustomerAsync(factory, Password);
        var (oldAccess, oldRefresh) = await LoginAsync(factory, email, Password);

        await AssertAddressesOkAsync(factory, oldAccess);

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var refreshResponse = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = oldRefresh });
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);

        var newAccess = await AuthHttpTestHelpers.ReadJsonPropertyAsync(refreshResponse, "accessToken");
        Assert.False(string.IsNullOrWhiteSpace(newAccess));

        await AssertAddressesUnauthorizedAsync(factory, oldAccess);
        await AssertAddressesOkAsync(factory, newAccess!);
    }

    [Fact]
    public async Task RefreshTokenReuse_InvalidatesActiveAccessTokenImmediately()
    {
        using var factory = new ApiWebApplicationFactory();
        var (_, email) = await AuthHttpTestHelpers.SeedCustomerAsync(factory, Password);
        var (_, firstRefresh) = await LoginAsync(factory, email, Password);

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var rotated = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = firstRefresh });
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        var activeAccess = await AuthHttpTestHelpers.ReadJsonPropertyAsync(rotated, "accessToken");
        Assert.False(string.IsNullOrWhiteSpace(activeAccess));
        await AssertAddressesOkAsync(factory, activeAccess!);

        // إعادة استخدام التوكن القديم تُبطل كل الجلسات فورًا.
        var reuse = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = firstRefresh });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal("AUTH_REFRESH_TOKEN_REUSED", await AuthHttpTestHelpers.ReadProblemPropertyAsync(reuse, "code"));

        await AssertAddressesUnauthorizedAsync(factory, activeAccess!);
    }

    [Fact]
    public async Task TokenWithRoleDifferentFromCurrentUserRole_IsRejected()
    {
        using var factory = new ApiWebApplicationFactory();
        var (user, sessionId) = factory.EnsureUserSession(2002, "Customer");

        // توكن يحمل دور Admin بينما المستخدم في قاعدة البيانات Customer.
        var forgedRoleToken = factory.CreateSignedToken(user.UserId, "Admin", user.SecurityStamp, sessionId);

        using var client = factory.CreateClientWithToken(forgedRoleToken);
        var response = await client.GetAsync("/api/AuditLogs");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeactivatedUser_AccessTokenIsRejectedImmediately()
    {
        using var factory = new ApiWebApplicationFactory();
        var (userId, email) = await AuthHttpTestHelpers.SeedCustomerAsync(factory, Password);
        var (access, _) = await LoginAsync(factory, email, Password);

        await AssertAddressesOkAsync(factory, access);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.UserId == userId);
            user.IsActive = false;
            await db.SaveChangesAsync();
        }

        await AssertAddressesUnauthorizedAsync(factory, access);
    }

    [Fact]
    public async Task LockedUser_AccessTokenIsRejectedDuringLockout_ThenWorksAfterItEnds()
    {
        using var factory = new ApiWebApplicationFactory();
        var (userId, email) = await AuthHttpTestHelpers.SeedCustomerAsync(factory, Password);
        var (access, _) = await LoginAsync(factory, email, Password);

        await AssertAddressesOkAsync(factory, access);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.UserId == userId);
            user.LockoutEnd = SystemClock.UtcNow.AddMinutes(15);
            await db.SaveChangesAsync();
        }

        await AssertAddressesUnauthorizedAsync(factory, access);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.UserId == userId);
            user.LockoutEnd = null;
            await db.SaveChangesAsync();
        }

        await AssertAddressesOkAsync(factory, access);
    }

    private static async Task<(string Access, string Refresh)> LoginAsync(
        ApiWebApplicationFactory factory,
        string email,
        string password)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.PostAsJsonAsync("/api/auth/login", new { emailOrPhone = email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var access = await AuthHttpTestHelpers.ReadJsonPropertyAsync(response, "accessToken");
        var refresh = await AuthHttpTestHelpers.ReadJsonPropertyAsync(response, "refreshToken");
        Assert.False(string.IsNullOrWhiteSpace(access));
        Assert.False(string.IsNullOrWhiteSpace(refresh));

        return (access!, refresh!);
    }

    private static async Task AssertLoginFailsAsync(ApiWebApplicationFactory factory, string email, string password)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.PostAsJsonAsync("/api/auth/login", new { emailOrPhone = email, password });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task AssertAddressesOkAsync(ApiWebApplicationFactory factory, string accessToken)
    {
        using var client = factory.CreateClientWithToken(accessToken);
        var response = await client.GetAsync("/api/Addresses/all");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task AssertAddressesUnauthorizedAsync(ApiWebApplicationFactory factory, string accessToken)
    {
        using var client = factory.CreateClientWithToken(accessToken);
        var response = await client.GetAsync("/api/Addresses/all");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
