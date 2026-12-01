using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RestoreOfferExpiryForPendingOffers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // العروض المعلّقة يجب أن يكون لها تاريخ انتهاء، أما المقبولة فتبقى مفتوحة.
            // نمنح العروض المعلّقة القديمة مهلة جديدة بدل تركها بقيمة NULL.
            migrationBuilder.Sql(@"
UPDATE [Offers]
SET [ExpiresAt] = DATEADD(DAY, 2, SYSUTCDATETIME())
WHERE [Status] = N'Pending'
  AND [ExpiresAt] IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
UPDATE [Offers]
SET [ExpiresAt] = NULL
WHERE [Status] = N'Pending';");
        }
    }
}
