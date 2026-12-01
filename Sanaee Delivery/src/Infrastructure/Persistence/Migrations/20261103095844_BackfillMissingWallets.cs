using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BackfillMissingWallets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // إنشاء محفظة برصيد صفر لكل مستخدم قديم لا يملك محفظة.
            // لا نلمس المحافظ الموجودة ولا نفعّل الحسابات المجمّدة تلقائيًا.
            migrationBuilder.Sql(
                """
                INSERT INTO [Wallets] ([Balance], [CreatedAt], [IsActive], [UserId])
                SELECT 0, SYSUTCDATETIME(), 1, u.[UserId]
                FROM [Users] AS u
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM [Wallets] AS w
                    WHERE w.[UserId] = u.[UserId]
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // لا نحذف المحافظ تلقائيًا عند التراجع لأنها قد تكون استُخدمت
            // بعد الترقية وأصبحت مرتبطة بحركات مالية.
        }
    }
}
