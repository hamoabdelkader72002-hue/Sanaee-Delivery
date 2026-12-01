using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexesAndConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WalletTransactions_WalletId",
                table: "WalletTransactions");

            migrationBuilder.DropIndex(
                name: "IX_UserPhones_UserId",
                table: "UserPhones");

            migrationBuilder.DropIndex(
                name: "UX_Offers_OrderId_ProviderId_Pending",
                table: "Offers");

            migrationBuilder.DropIndex(
                name: "IX_Messages_OrderId",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Addresses_UserId",
                table: "Addresses");

            migrationBuilder.RenameIndex(
                name: "IX_UserPhones_PhoneNumber",
                table: "UserPhones",
                newName: "UX_UserPhones_PhoneNumber");

            migrationBuilder.CreateIndex(
                name: "IX_WalletTransactions_WalletId_CreatedAt",
                table: "WalletTransactions",
                columns: new[] { "WalletId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_UserPhones_UserId_Default",
                table: "UserPhones",
                column: "UserId",
                unique: true,
                filter: "[IsDefault] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_Status_CreatedAt",
                table: "Payments",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_CreatedAt",
                table: "Orders",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_Offers_OrderId_ProviderId_NonCancelledRejected",
                table: "Offers",
                columns: new[] { "OrderId", "ProviderId" },
                unique: true,
                filter: "[Status] <> N'Cancelled' AND [Status] <> N'Rejected'");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_OrderId_SentAt",
                table: "Messages",
                columns: new[] { "OrderId", "SentAt" });

            migrationBuilder.CreateIndex(
                name: "UX_Addresses_UserId_Default",
                table: "Addresses",
                column: "UserId",
                unique: true,
                filter: "[IsDefault] = 1 AND [IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WalletTransactions_WalletId_CreatedAt",
                table: "WalletTransactions");

            migrationBuilder.DropIndex(
                name: "UX_UserPhones_UserId_Default",
                table: "UserPhones");

            migrationBuilder.DropIndex(
                name: "IX_Payments_Status_CreatedAt",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Orders_Status_CreatedAt",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "UX_Offers_OrderId_ProviderId_NonCancelledRejected",
                table: "Offers");

            migrationBuilder.DropIndex(
                name: "IX_Messages_OrderId_SentAt",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "UX_Addresses_UserId_Default",
                table: "Addresses");

            migrationBuilder.RenameIndex(
                name: "UX_UserPhones_PhoneNumber",
                table: "UserPhones",
                newName: "IX_UserPhones_PhoneNumber");

            migrationBuilder.CreateIndex(
                name: "IX_WalletTransactions_WalletId",
                table: "WalletTransactions",
                column: "WalletId");

            migrationBuilder.CreateIndex(
                name: "IX_UserPhones_UserId",
                table: "UserPhones",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UX_Offers_OrderId_ProviderId_Pending",
                table: "Offers",
                columns: new[] { "OrderId", "ProviderId" },
                unique: true,
                filter: "[Status] = N'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_OrderId",
                table: "Messages",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Addresses_UserId",
                table: "Addresses",
                column: "UserId");
        }
    }
}
