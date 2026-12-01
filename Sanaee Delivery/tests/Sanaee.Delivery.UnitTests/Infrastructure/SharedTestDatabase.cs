using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Infrastructure;

/// <summary>
/// قاعدة SQLite على ملف مؤقت، تسمح بفتح أكثر من DbContext/UnitOfWork مستقل
/// على نفس البيانات. تُستخدم لاختبارات التزامن الحقيقية بدل قاعدة :memory:
/// التي تكون معزولة لكل اتصال.
/// </summary>
internal sealed class SharedTestDatabase : IAsyncDisposable
{
    private readonly string _databasePath;
    private readonly DbContextOptions<AppDbContext> _options;

    private SharedTestDatabase(string databasePath, DbContextOptions<AppDbContext> options)
    {
        _databasePath = databasePath;
        _options = options;
    }

    public static async Task<SharedTestDatabase> CreateAsync()
    {
        var databasePath = Path.Combine(
            Path.GetTempPath(),
            $"sanaee-tests-{Guid.NewGuid():N}.db");

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={databasePath};Default Timeout=30;Pooling=False")
            .ReplaceService<IModelCustomizer, SqliteModelCustomizer>()
            .AddInterceptors(
                new global::Infrastructure.Persistence.Interceptors.SoftDeleteInterceptor(),
                new SqliteRowVersionInterceptor())
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();

        return new SharedTestDatabase(databasePath, options);
    }

    /// <summary>ينشئ سياقًا جديدًا مستقلًا بنفس قاعدة البيانات.</summary>
    public TestDatabaseScope CreateScope()
    {
        var context = new AppDbContext(_options);
        return new TestDatabaseScope(context, new UnitOfWork(context));
    }

    public async ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();

        foreach (var path in new[] { _databasePath, $"{_databasePath}-wal", $"{_databasePath}-shm" })
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (IOException)
            {
                // ملف مؤقت: فشل الحذف لا يُفشل الاختبار.
            }
        }

        await Task.CompletedTask;
    }
}

internal sealed class TestDatabaseScope(AppDbContext context, UnitOfWork unitOfWork)
    : IAsyncDisposable
{
    public AppDbContext Context { get; } = context;
    public UnitOfWork UnitOfWork { get; } = unitOfWork;

    public async ValueTask DisposeAsync()
    {
        UnitOfWork.Dispose();
        await Context.DisposeAsync();
    }
}
