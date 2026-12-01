using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Persistence.Seed
{
    /// <summary>
    /// نقطة موحدة لتطبيق Migrations وتشغيل الـ Seeders في بيئة التطوير.
    /// لا تعمل إلا عند تفعيل الإعدادات صراحةً.
    /// </summary>
    public static class DbInitializer
    {
        public static async Task InitializeAsync(
            IServiceProvider services,
            IConfiguration configuration,
            ILogger logger,
            CancellationToken cancellationToken = default)
        {
            var applyMigrations = ReadBool(configuration, "Database:ApplyMigrationsOnStartup", false);
            var runSeeders = ReadBool(configuration, "Database:RunSeedersOnStartup", false);

            if (!applyMigrations && !runSeeders)
            {
                logger.LogDebug("Database initialization is disabled by configuration.");
                return;
            }

            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            if (applyMigrations)
            {
                var pending = await context.Database.GetPendingMigrationsAsync(cancellationToken);
                if (pending.Any())
                {
                    logger.LogInformation("Applying {Count} pending database migration(s).", pending.Count());
                    await context.Database.MigrateAsync(cancellationToken);
                }
                else
                {
                    logger.LogInformation("Database is up to date. No pending migrations.");
                }
            }

            if (!runSeeders)
                return;

            foreach (var seeder in scope.ServiceProvider.GetServices<IDataSeeder>())
            {
                logger.LogInformation("Running database seeder {Seeder}.", seeder.GetType().Name);
                await seeder.SeedAsync(context, cancellationToken);
            }
        }

        private static bool ReadBool(IConfiguration configuration, string key, bool fallback)
        {
            var raw = configuration[key];
            return bool.TryParse(raw, out var value) ? value : fallback;
        }
    }

    public interface IDataSeeder
    {
        Task SeedAsync(AppDbContext context, CancellationToken cancellationToken);
    }
}
