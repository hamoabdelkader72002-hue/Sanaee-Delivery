using System.Net;
using System.Text.Json;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Sanaee.Delivery.UnitTests.Contract;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Auth;

internal static class AuthHttpTestHelpers
{
    public static async Task<(int UserId, string Email)> SeedCustomerAsync(
        ApiWebApplicationFactory factory,
        string password,
        bool isActive = true)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var email = $"user-{Guid.NewGuid():N}@example.com";
        var user = new User
        {
            FirstName = "Test",
            LastName = "Customer",
            Email = email,
            HashedPassword = TestSecurity.PasswordHasher().Hash(password),
            Type = UserType.Customer,
            IsActive = isActive,
            CreatedAt = SystemClock.UtcNow
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return (user.UserId, email);
    }

    public static async Task<string?> ReadJsonPropertyAsync(HttpResponseMessage response, string propertyName)
    {
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);

        return document.RootElement.TryGetProperty(propertyName, out var value) &&
               value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    public static async Task<string?> ReadProblemPropertyAsync(HttpResponseMessage response, string propertyName)
    {
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        return GetProblemProperty(document.RootElement, propertyName);
    }

    public static string? GetProblemProperty(JsonElement root, string propertyName)
    {
        if (root.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String)
            return value.GetString();

        if (root.TryGetProperty("extensions", out var extensions) &&
            extensions.TryGetProperty(propertyName, out var nested) &&
            nested.ValueKind == JsonValueKind.String)
        {
            return nested.GetString();
        }

        return null;
    }

    /// <summary>
    /// يضبط RemoteIpAddress قبل تشغيل أي Middleware في التطبيق لمحاكاة اتصال من عنوان معروف.
    /// TestServer يترك RemoteIpAddress فارغًا افتراضيًا، وعندها يتصرف ForwardedHeadersMiddleware
    /// كأن الاتصال من وكيل موثوق.
    /// </summary>
    internal sealed class FixedRemoteIpStartupFilter(string ipAddress) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return app =>
            {
                app.Use(async (context, nextMiddleware) =>
                {
                    context.Connection.RemoteIpAddress = IPAddress.Parse(ipAddress);
                    await nextMiddleware();
                });

                next(app);
            };
        }
    }
}
