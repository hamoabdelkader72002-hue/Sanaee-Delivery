using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FinancialIntegrityFixes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Offers_OrderId_ProviderId_NonCancelledRejected",
                table: "Offers");

            migrationBuilder.AddColumn<decimal>(
                name: "CommissionAmount",
                table: "Payments",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CommissionRate",
                table: "Payments",
                type: "decimal(9,6)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ProviderShareAmount",
                table: "Payments",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_Offers_OrderId_ProviderId_NonCancelledRejected",
                table: "Offers",
                columns: new[] { "OrderId", "ProviderId" },
                unique: true,
                filter: "[Status] <> N'Cancelled' AND [Status] <> N'Rejected' AND [Status] <> N'Expired'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Offers_OrderId_ProviderId_NonCancelledRejected",
                table: "Offers");

            migrationBuilder.DropColumn(
                name: "CommissionAmount",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "CommissionRate",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ProviderShareAmount",
                table: "Payments");

            migrationBuilder.CreateIndex(
                name: "UX_Offers_OrderId_ProviderId_NonCancelledRejected",
                table: "Offers",
                columns: new[] { "OrderId", "ProviderId" },
                unique: true,
                filter: "[Status] <> N'Cancelled' AND [Status] <> N'Rejected'");
        }
    }
}
