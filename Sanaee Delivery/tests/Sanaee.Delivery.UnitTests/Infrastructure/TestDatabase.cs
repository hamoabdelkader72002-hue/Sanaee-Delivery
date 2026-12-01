using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;

namespace Sanaee.Delivery.UnitTests.Infrastructure;

internal sealed class TestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    private TestDatabase(SqliteConnection connection, AppDbContext context, UnitOfWork unitOfWork)
    {
        _connection = connection;
        Context = context;
        UnitOfWork = unitOfWork;
    }

    public AppDbContext Context { get; }
    public UnitOfWork UnitOfWork { get; }

    public static async Task<TestDatabase> CreateAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .ReplaceService<Microsoft.EntityFrameworkCore.Infrastructure.IModelCustomizer, SqliteModelCustomizer>()
            .AddInterceptors(
                new global::Infrastructure.Persistence.Interceptors.SoftDeleteInterceptor(),
                new SqliteRowVersionInterceptor())
            .Options;

        var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();

        return new TestDatabase(connection, context, new UnitOfWork(context));
    }

    public async ValueTask DisposeAsync()
    {
        UnitOfWork.Dispose();
        await _connection.DisposeAsync();
    }
}
