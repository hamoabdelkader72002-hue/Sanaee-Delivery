using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExpandEncryptedSensitiveData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // مرحلة Expand: نضيف الأعمدة الجديدة فقط ونُبقي الأعمدة القديمة
            // (NationalNumber / PhoneNumber) حتى تتم تعبئة البيانات المشفّرة،
            // ثم تُحذف في ترحيل Contract لاحق.
            migrationBuilder.RenameColumn(
                name: "Password",
                table: "Users",
                newName: "HashedPassword");

            migrationBuilder.AddColumn<string>(
                name: "EncryptedPhoneNumber",
                table: "UserPhones",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhoneNumberHash",
                table: "UserPhones",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhoneNumberLast4",
                table: "UserPhones",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EncryptedNationalNumber",
                table: "Providers",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NationalNumberHash",
                table: "Providers",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NationalNumberLast4",
                table: "Providers",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EncryptedPhoneNumber",
                table: "UserPhones");

            migrationBuilder.DropColumn(
                name: "PhoneNumberHash",
                table: "UserPhones");

            migrationBuilder.DropColumn(
                name: "PhoneNumberLast4",
                table: "UserPhones");

            migrationBuilder.DropColumn(
                name: "EncryptedNationalNumber",
                table: "Providers");

            migrationBuilder.DropColumn(
                name: "NationalNumberHash",
                table: "Providers");

            migrationBuilder.DropColumn(
                name: "NationalNumberLast4",
                table: "Providers");

            migrationBuilder.RenameColumn(
                name: "HashedPassword",
                table: "Users",
                newName: "Password");
        }
    }
}
