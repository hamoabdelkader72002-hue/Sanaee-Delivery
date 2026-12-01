using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveOfferExpiryAndAddUniquePendingOfferIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Offers_OrderId",
                table: "Offers");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpiresAt",
                table: "Offers",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            // لم يعد للعروض تاريخ انتهاء؛ ننظف القيم القديمة.
            migrationBuilder.Sql("UPDATE [Offers] SET [ExpiresAt] = NULL;");

            // توحيد القيمة القديمة المكتوبة بحروف صغيرة قبل إنشاء الفهرس المفلتر.
            migrationBuilder.Sql("UPDATE [Offers] SET [Status] = N'Pending' WHERE [Status] = N'pending';");

            migrationBuilder.CreateIndex(
                name: "UX_Offers_OrderId_ProviderId_Pending",
                table: "Offers",
                columns: new[] { "OrderId", "ProviderId" },
                unique: true,
                filter: "[Status] = N'Pending'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Offers_OrderId_ProviderId_Pending",
                table: "Offers");

            migrationBuilder.Sql("UPDATE [Offers] SET [ExpiresAt] = DATEADD(DAY, 2, [CreatedAt]) WHERE [ExpiresAt] IS NULL;");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpiresAt",
                table: "Offers",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Offers_OrderId",
                table: "Offers",
                column: "OrderId");
        }
    }
}
