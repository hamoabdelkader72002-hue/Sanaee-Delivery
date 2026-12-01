using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMessageKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // نضيف العمود nullable أولًا، ثم نملأ كل رسالة قديمة بمفتاح فريد،
            // ثم نجعله إلزاميًا وننشئ الفهرس الفريد.
            migrationBuilder.AddColumn<Guid>(
                name: "MessageKey",
                table: "Messages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE [Messages] SET [MessageKey] = NEWID() WHERE [MessageKey] IS NULL;");

            migrationBuilder.AlterColumn<Guid>(
                name: "MessageKey",
                table: "Messages",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Messages_MessageKey",
                table: "Messages",
                column: "MessageKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Messages_MessageKey",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "MessageKey",
                table: "Messages");
        }
    }
}
