using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Sanaee.Delivery.UnitTests.Infrastructure;

/// <summary>
/// SQLite لا يدعم أعمدة rowversion التي يولّدها SQL Server تلقائيًا.
/// هذا الـ Interceptor يحاكي سلوكها في الاختبارات فقط: يضع قيمة جديدة عند
/// الإضافة والتعديل، فتصبح جملة UPDATE شرطية بالقيمة الأصلية وتكشف التعارض
/// تمامًا كما يحدث على SQL Server.
/// </summary>
internal sealed class SqliteRowVersionInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ApplyRowVersions(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ApplyRowVersions(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void ApplyRowVersions(DbContext? context)
    {
        if (context is null)
            return;

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
                continue;

            var property = entry.Metadata.FindProperty("RowVersion");

            if (property is null ||
                !property.IsConcurrencyToken ||
                property.ClrType != typeof(byte[]))
            {
                continue;
            }

            entry.Property("RowVersion").CurrentValue = Guid.NewGuid().ToByteArray();
        }
    }
}
