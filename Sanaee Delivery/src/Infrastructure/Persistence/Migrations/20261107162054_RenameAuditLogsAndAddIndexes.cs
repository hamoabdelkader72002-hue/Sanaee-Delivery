using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameAuditLogsAndAddIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AduitLogs_Users_PerformedById",
                table: "AduitLogs");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AduitLogs",
                table: "AduitLogs");

            migrationBuilder.RenameTable(
                name: "AduitLogs",
                newName: "AuditLogs");

            migrationBuilder.RenameIndex(
                name: "IX_AduitLogs_PerformedById",
                table: "AuditLogs",
                newName: "IX_AuditLogs_PerformedById");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AuditLogs",
                table: "AuditLogs",
                column: "LogId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_CreatedDate",
                table: "AuditLogs",
                column: "CreatedDate");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EntityName_Action_IsSelfAction",
                table: "AuditLogs",
                columns: new[] { "EntityName", "Action", "IsSelfAction" });

            migrationBuilder.AddForeignKey(
                name: "FK_AuditLogs_Users_PerformedById",
                table: "AuditLogs",
                column: "PerformedById",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AuditLogs_Users_PerformedById",
                table: "AuditLogs");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AuditLogs",
                table: "AuditLogs");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_CreatedDate",
                table: "AuditLogs");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_EntityName_Action_IsSelfAction",
                table: "AuditLogs");

            migrationBuilder.RenameTable(
                name: "AuditLogs",
                newName: "AduitLogs");

            migrationBuilder.RenameIndex(
                name: "IX_AuditLogs_PerformedById",
                table: "AduitLogs",
                newName: "IX_AduitLogs_PerformedById");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AduitLogs",
                table: "AduitLogs",
                column: "LogId");

            migrationBuilder.AddForeignKey(
                name: "FK_AduitLogs_Users_PerformedById",
                table: "AduitLogs",
                column: "PerformedById",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
