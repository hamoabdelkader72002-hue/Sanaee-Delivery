using API.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.IdentityModel.Tokens;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Contract;

/// <summary>
/// مضيف API حقيقي للاختبارات، لكنه يستبدل SQL Server بـ SQLite داخلية
/// ويعطّل الخدمات الخلفية حتى لا تتداخل مع الاختبارات.
/// </summary>
public sealed class ApiWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly Action<IWebHostBuilder>? _customize;

    public ApiWebApplicationFactory()
    {
    }

    /// <summary>
    /// نسخة اختبارية تسمح بإضافة إعدادات Host (مثل مفاتيح JWT المتعددة أو الوكلاء الموثوقين)
    /// قبل تشغيل البرنامج.
    /// </summary>
    internal ApiWebApplicationFactory(Action<IWebHostBuilder> customize)
    {
        _customize = customize;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Program.cs يقرأ إعدادات JWT قبل builder.Build()، لذا نضعها في Host Configuration
        // حتى تكون متاحة له مباشرة (ConfigureAppConfiguration تُطبَّق بعد قراءة Program للإعدادات).
        builder.UseSetting("Jwt:Issuer", "Sanaee.Delivery.Tests");
        builder.UseSetting("Jwt:Audience", "Sanaee.Delivery.Tests.Clients");
        builder.UseSetting("Jwt:SigningKey", "MDEyMzQ1Njc4OWFiY2RlZjAxMjM0NTY3ODlhYmNkZWY=");
        builder.UseSetting("Jwt:AccessTokenMinutes", "15");
        builder.UseSetting("Jwt:RefreshTokenDays", "14");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "DataSource=:memory:",
                ["PlatformPolicy:CommissionRate"] = "0.10",
                ["PlatformPolicy:CashOtpLifetimeHours"] = "24",
                ["PlatformPolicy:CashOtpMaxAttempts"] = "5",
                ["PlatformPolicy:AllowNegativeProviderBalanceOnRefund"] = "true",
                ["Stripe:SecretKey"] = string.Empty,
                ["Stripe:PublishableKey"] = string.Empty,
                ["Stripe:WebhookSecret"] = string.Empty,
                ["Encryption:MasterKey"] = "XTzQhXD8swxWPZAbMkHcGTD55kHDEZ71CvXtEIJRNuk=",
                ["Encryption:LookupKey"] = "IstRA69WK4kHsPYrFmfCNanBbxkPP7vw8im9g2Y/wVg=",
                ["Jwt:Issuer"] = "Sanaee.Delivery.Tests",
                ["Jwt:Audience"] = "Sanaee.Delivery.Tests.Clients",
                ["Jwt:SigningKey"] = "MDEyMzQ1Njc4OWFiY2RlZjAxMjM0NTY3ODlhYmNkZWY=",
                ["Jwt:AccessTokenMinutes"] = "15",
                ["Jwt:RefreshTokenDays"] = "14"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<AppDbContext>();

            // EF Core 9+ يسجّل إعدادات الخيارات كخدمات مستقلة، ووجود إعداد
            // SQL Server بجانب SQLite يسبب تعارضًا حتى لو استُبدل DbContext.
            var optionsConfigurations = services
                .Where(descriptor =>
                    descriptor.ServiceType.IsGenericType &&
                    descriptor.ServiceType.GetGenericTypeDefinition().Name ==
                    "IDbContextOptionsConfiguration`1" &&
                    descriptor.ServiceType.GetGenericArguments()[0] == typeof(AppDbContext))
                .ToList();

            foreach (var descriptor in optionsConfigurations)
                services.Remove(descriptor);

            var backgroundServices = services
                .Where(descriptor =>
                    descriptor.ServiceType == typeof(IHostedService) &&
                    (descriptor.ImplementationType == typeof(NotificationBackgroundService) ||
                     descriptor.ImplementationType == typeof(OutboxProcessor)))
                .ToList();

            foreach (var descriptor in backgroundServices)
                services.Remove(descriptor);

            _connection.Open();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .ReplaceService<IModelCustomizer, SqliteModelCustomizer>()
                .AddInterceptors(
                    new global::Infrastructure.Persistence.Interceptors.SoftDeleteInterceptor(),
                    new SqliteRowVersionInterceptor())
                .Options;

            services.AddScoped(_ => new AppDbContext(options));
        });

        _customize?.Invoke(builder);
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>()
            .Database.EnsureCreated();

        return host;
    }

    /// <summary>
    /// يتأكد من وجود مستخدم نشط بالمعرّف المطلوب (ينشئه إن لم يكن موجودًا)
    /// وينشئ له جلسة Refresh Token نشطة تُستخدم لربط الـ Access Token بها (claim sid).
    /// </summary>
    public (User User, Guid SessionId) EnsureUserSession(int userId, string role)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = db.Users.IgnoreQueryFilters().SingleOrDefault(u => u.UserId == userId);
        if (user is null)
        {
            user = new User
            {
                UserId = userId,
                FirstName = "Test",
                LastName = role,
                Email = $"test-{userId}-{Guid.NewGuid():N}@example.com",
                HashedPassword = "not-used",
                Type = Enum.Parse<UserType>(role, ignoreCase: true),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            db.Users.Add(user);
            db.SaveChanges();
        }

        var sessionId = Guid.NewGuid();
        db.RefreshTokens.Add(new RefreshToken
        {
            RefreshTokenId = sessionId,
            UserId = user.UserId,
            TokenHash = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
            CreatedAt = DateTime.UtcNow,
            ExpiredAt = DateTime.UtcNow.AddDays(1),
            Description = "test-session"
        });
        db.SaveChanges();

        return (user, sessionId);
    }

    /// <summary>ينشئ توكن JWT اختباريًا يحمل sub/role/stamp/sid بنفس إعدادات الاختبار.</summary>
    public string CreateSignedToken(
        int userId,
        string role,
        string securityStamp,
        Guid sessionId,
        string? keyBase64 = null,
        string? kid = null,
        DateTime? expires = null,
        DateTime? notBefore = null)
    {
        var key = new SymmetricSecurityKey(
            Convert.FromBase64String(keyBase64 ?? TestSecurity.JwtKey1));

        if (kid is not null)
            key.KeyId = kid;

        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: TestSecurity.JwtIssuer,
            audience: TestSecurity.JwtAudience,
            claims: new[]
            {
                new Claim("sub", userId.ToString()),
                new Claim("role", role),
                new Claim("stamp", securityStamp),
                new Claim("sid", sessionId.ToString("N"))
            },
            notBefore: notBefore ?? DateTime.UtcNow.AddMinutes(-1),
            expires: expires ?? DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>
    /// ينشئ عميل HTTP مصادَقًا بتوكن JWT اختباري مربوط بمستخدم وجلسة نشطين
    /// (مطلوب لأن API يتحقق من SecurityStamp والجلسة عند كل طلب).
    /// </summary>
    public HttpClient CreateAuthenticatedClient(int userId = 1, string role = "Admin")
    {
        var (user, sessionId) = EnsureUserSession(userId, role);
        var token = CreateSignedToken(user.UserId, role, user.SecurityStamp, sessionId);
        return CreateClientWithToken(token);
    }

    /// <summary>ينشئ عميلًا يحمل توكن Bearer جاهزًا (صالحًا أو تالفًا/منتهيًا حسب الاختبار).</summary>
    public HttpClient CreateClientWithToken(string token)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            _connection.Dispose();
    }
}
