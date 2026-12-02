using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryWorkPermits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProviderDocuments_ProviderId_Type",
                table: "ProviderDocuments");

            migrationBuilder.AddColumn<int>(
                name: "CategoryId",
                table: "ProviderDocuments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProviderDocuments_CategoryId",
                table: "ProviderDocuments",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderDocuments_ProviderId_Type",
                table: "ProviderDocuments",
                columns: new[] { "ProviderId", "Type" },
                unique: true,
                filter: "[CategoryId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderDocuments_ProviderId_Type_CategoryId",
                table: "ProviderDocuments",
                columns: new[] { "ProviderId", "Type", "CategoryId" },
                unique: true,
                filter: "[CategoryId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_ProviderDocuments_Categories_CategoryId",
                table: "ProviderDocuments",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "CategoryId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProviderDocuments_Categories_CategoryId",
                table: "ProviderDocuments");

            migrationBuilder.DropIndex(
                name: "IX_ProviderDocuments_CategoryId",
                table: "ProviderDocuments");

            migrationBuilder.DropIndex(
                name: "IX_ProviderDocuments_ProviderId_Type",
                table: "ProviderDocuments");

            migrationBuilder.DropIndex(
                name: "IX_ProviderDocuments_ProviderId_Type_CategoryId",
                table: "ProviderDocuments");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "ProviderDocuments");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderDocuments_ProviderId_Type",
                table: "ProviderDocuments",
                columns: new[] { "ProviderId", "Type" },
                unique: true);
        }
    }
}
