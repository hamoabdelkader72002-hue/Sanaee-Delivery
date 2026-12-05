using API.Services;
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

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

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
                ["Encryption:LookupKey"] = "IstRA69WK4kHsPYrFmfCNanBbxkPP7vw8im9g2Y/wVg="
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
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>()
            .Database.EnsureCreated();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            _connection.Dispose();
    }
}
