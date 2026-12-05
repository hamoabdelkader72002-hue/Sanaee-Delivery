using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FinalizeEncryptedSensitiveData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // إزالة الفهرس الفريد القديم قبل حذف العمود القديم،
            // ثم إعادة استخدام نفس الاسم لفهرس الـHash الجديد.
            migrationBuilder.DropIndex(
                name: "UX_UserPhones_PhoneNumber",
                table: "UserPhones");

            migrationBuilder.DropIndex(
                name: "IX_Providers_NationalNumber",
                table: "Providers");

            migrationBuilder.DropColumn(
                name: "PhoneNumber",
                table: "UserPhones");

            migrationBuilder.DropColumn(
                name: "NationalNumber",
                table: "Providers");

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumberLast4",
                table: "UserPhones",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(4)",
                oldMaxLength: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumberHash",
                table: "UserPhones",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EncryptedPhoneNumber",
                table: "UserPhones",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "NationalNumberLast4",
                table: "Providers",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(4)",
                oldMaxLength: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "NationalNumberHash",
                table: "Providers",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EncryptedNationalNumber",
                table: "Providers",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_UserPhones_PhoneNumber",
                table: "UserPhones",
                column: "PhoneNumberHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Providers_NationalNumberHash",
                table: "Providers",
                column: "NationalNumberHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_UserPhones_PhoneNumber",
                table: "UserPhones");

            migrationBuilder.DropIndex(
                name: "IX_Providers_NationalNumberHash",
                table: "Providers");

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumberLast4",
                table: "UserPhones",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(4)",
                oldMaxLength: 4);

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumberHash",
                table: "UserPhones",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64);

            migrationBuilder.AlterColumn<string>(
                name: "EncryptedPhoneNumber",
                table: "UserPhones",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "NationalNumberLast4",
                table: "Providers",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(4)",
                oldMaxLength: 4);

            migrationBuilder.AlterColumn<string>(
                name: "NationalNumberHash",
                table: "Providers",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64);

            migrationBuilder.AlterColumn<string>(
                name: "EncryptedNationalNumber",
                table: "Providers",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AddColumn<string>(
                name: "PhoneNumber",
                table: "UserPhones",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NationalNumber",
                table: "Providers",
                type: "nvarchar(28)",
                maxLength: 28,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "UX_UserPhones_PhoneNumber",
                table: "UserPhones",
                column: "PhoneNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Providers_NationalNumber",
                table: "Providers",
                column: "NationalNumber",
                unique: true);
        }
    }
}
