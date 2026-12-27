using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Sanaee.Delivery.UnitTests.Contract;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Auth;

/// <summary>
/// اختبارات HTTP لطبقة المصادقة والتفويض: 401 بلا توكن/بتوكن تالف،
/// 403 عند نقص الدور أو محاولة الوصول لبيانات مستخدم آخر (IDOR).
/// </summary>
public sealed class AuthContractTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory _factory;
    private readonly HttpClient _anonymous;

    public AuthContractTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
        _anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401WithBearerChallenge()
    {
        var response = await _anonymous.GetAsync("/api/Addresses/all");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("Bearer", response.Headers.WwwAuthenticate.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithMalformedToken_Returns401()
    {
        using var client = _factory.CreateClientWithToken("not-a-jwt");

        var response = await client.GetAsync("/api/Addresses/all");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithExpiredToken_Returns401()
    {
        var expired = CreateToken(
            userId: 1001,
            role: nameof(UserType.Customer),
            expires: DateTime.UtcNow.AddMinutes(-10),
            keyBase64: TestSecurity.JwtKey1);
        using var client = _factory.CreateClientWithToken(expired);

        var response = await client.GetAsync("/api/Addresses/all");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithTokenSignedByWrongKey_Returns401()
    {
        var forged = CreateToken(
            userId: 1001,
            role: nameof(UserType.Customer),
            expires: DateTime.UtcNow.AddMinutes(10),
            keyBase64: TestSecurity.JwtKey2);
        using var client = _factory.CreateClientWithToken(forged);

        var response = await client.GetAsync("/api/Addresses/all");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithValidToken_ReturnsOk()
    {
        using var client = _factory.CreateAuthenticatedClient(1001, nameof(UserType.Customer));

        var response = await client.GetAsync("/api/Addresses/all");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_WithCustomerToken_Returns403()
    {
        using var client = _factory.CreateAuthenticatedClient(1001, nameof(UserType.Customer));

        var response = await client.GetAsync("/api/AuditLogs");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ProviderOnlyEndpoint_WithCustomerToken_Returns403()
    {
        using var client = _factory.CreateAuthenticatedClient(1001, nameof(UserType.Customer));

        var response = await client.GetAsync("/api/Orders/provider");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Customer_CannotReadAnotherCustomersProfile_Returns403Problem()
    {
        var (customerA, customerB) = await SeedCustomersAsync();
        using var clientA = _factory.CreateAuthenticatedClient(customerA, nameof(UserType.Customer));

        var forbidden = await clientA.GetAsync($"/api/Customers/{customerB}");

        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal("application/problem+json", forbidden.Content.Headers.ContentType?.MediaType);
        Assert.Equal(
            "FORBIDDEN",
            await AuthHttpTestHelpers.ReadProblemPropertyAsync(forbidden, "code"));

        // نفس العميل يستطيع قراءة ملفه الشخصي.
        var own = await clientA.GetAsync($"/api/Customers/{customerA}");
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
    }

    [Fact]
    public async Task Customer_CannotReadAnotherCustomersAddress_Returns404()
    {
        var (customerA, customerB) = await SeedCustomersAsync();
        var addressId = await SeedAddressAsync(customerB);

        using var clientA = _factory.CreateAuthenticatedClient(customerA, nameof(UserType.Customer));
        var hidden = await clientA.GetAsync($"/api/Addresses/details/{addressId}");

        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);

        using var clientB = _factory.CreateAuthenticatedClient(customerB, nameof(UserType.Customer));
        var own = await clientB.GetAsync($"/api/Addresses/details/{addressId}");

        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
    }

    [Fact]
    public async Task Customer_CannotCancelAnotherCustomersOrder_Returns404_AndLeavesOrderUnchanged()
    {
        var (customerA, customerB) = await SeedCustomersAsync();
        var orderId = await SeedPendingOrderAsync(customerB);

        using var clientA = _factory.CreateAuthenticatedClient(customerA, nameof(UserType.Customer));
        var response = await clientA.PatchAsJsonAsync(
            "/api/Orders/customer-cancel",
            new { orderId, reasonId = 1, notes = (string?)null });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var order = await db.Orders.AsNoTracking().SingleAsync(o => o.Id == orderId);
        Assert.Equal(OrderStatus.Pending, order.Status);
    }

    private async Task<(int CustomerA, int CustomerB)> SeedCustomersAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var suffix = Guid.NewGuid().ToString("N")[..12];
        var a = NewCustomer($"a-{suffix}@example.com");
        var b = NewCustomer($"b-{suffix}@example.com");

        db.Users.AddRange(a, b);
        await db.SaveChangesAsync();

        return (a.UserId, b.UserId);
    }

    private async Task<int> SeedAddressAsync(int userId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var address = new Address
        {
            UserId = userId,
            Title = "المنزل",
            City = "القاهرة",
            Region = "مدينة نصر",
            Street = "شارع الاختبار",
            IsDefault = true
        };

        db.Addresses.Add(address);
        await db.SaveChangesAsync();

        return address.AddressId;
    }

    private async Task<int> SeedPendingOrderAsync(int userId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var category = new Category
        {
            Name = $"cat-{Guid.NewGuid():N}"[..20],
            IsActive = true
        };
        var address = new Address
        {
            UserId = userId,
            Title = "العنوان",
            City = "القاهرة",
            Region = "مدينة نصر",
            Street = "شارع الاختبار",
            IsDefault = false
        };

        db.Categories.Add(category);
        db.Addresses.Add(address);
        await db.SaveChangesAsync();

        var order = new Order
        {
            UserId = userId,
            CategoryId = category.CategoryId,
            AddressId = address.AddressId,
            ProblemDescription = "طلب اختباري",
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        return order.Id;
    }

    private static User NewCustomer(string email) => new()
    {
        FirstName = "Test",
        LastName = "Customer",
        Email = email,
        HashedPassword = "not-used",
        Type = UserType.Customer,
        IsActive = true,
        CreatedAt = DateTime.UtcNow
    };

    private static string CreateToken(int userId, string role, DateTime expires, string keyBase64)
    {
        var key = new SymmetricSecurityKey(Convert.FromBase64String(keyBase64));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: TestSecurity.JwtIssuer,
            audience: TestSecurity.JwtAudience,
            claims: new[]
            {
                new Claim("sub", userId.ToString()),
                new Claim("role", role)
            },
            notBefore: DateTime.UtcNow.AddMinutes(-30),
            expires: expires,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
