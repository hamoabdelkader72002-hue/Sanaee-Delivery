using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Sanaee.Delivery.UnitTests.Infrastructure;

/// <summary>
/// يزيل أنواع الأعمدة الخاصة بـ SQL Server (nvarchar, datetime2, rowversion)
/// حتى يستطيع SQLite إنشاء قاعدة الاختبار. هذا لا يغيّر قاعدة الإنتاج.
/// </summary>
internal sealed class SqliteModelCustomizer(ModelCustomizerDependencies dependencies)
    : ModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.GetColumnType() is not null)
                    property.SetColumnType(null);

                if (property.ClrType == typeof(byte[]) &&
                    property.IsConcurrencyToken)
                {
                    property.ValueGenerated = ValueGenerated.Never;
                    // SQL Server يملأ rowversion تلقائيًا، أما SQLite فلا يدعمه.
                    property.IsNullable = true;
                }
            }

            // SQL Server filtered indexes تستخدم N'...' و[] وهي غير متوافقة مع SQLite.
            foreach (var index in entityType.GetIndexes())
            {
                if (index.GetFilter() is not null)
                    index.SetFilter(null);
            }
        }
    }
}
