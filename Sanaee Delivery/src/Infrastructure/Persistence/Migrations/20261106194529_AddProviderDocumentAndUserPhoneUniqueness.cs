using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProviderDocumentAndUserPhoneUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProviderDocuments_ProviderId",
                table: "ProviderDocuments");

            // تنظيف وتوحيد أرقام الهواتف قبل إضافة القيد الفريد.
            migrationBuilder.Sql("""
                UPDATE UserPhones
                SET PhoneNumber = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(
                    LTRIM(RTRIM(PhoneNumber)), ' ', ''), '-', ''), '(', ''), ')', ''), '.', '');

                UPDATE UserPhones
                SET PhoneNumber = CASE
                    WHEN PhoneNumber LIKE '00%' THEN '+' + SUBSTRING(PhoneNumber, 3, 20)
                    WHEN PhoneNumber LIKE '+%' THEN PhoneNumber
                    WHEN PhoneNumber LIKE '20%' AND LEN(PhoneNumber) = 12 THEN '+' + PhoneNumber
                    WHEN PhoneNumber LIKE '0%' AND LEN(PhoneNumber) = 11 THEN '+20' + SUBSTRING(PhoneNumber, 2, 20)
                    WHEN PhoneNumber LIKE '1%' AND LEN(PhoneNumber) = 10 THEN '+20' + PhoneNumber
                    ELSE PhoneNumber
                END;

                ;WITH RankedPhones AS (
                    SELECT up.PhoneId,
                           ROW_NUMBER() OVER (
                               PARTITION BY up.PhoneNumber
                               ORDER BY CASE WHEN u.IsActive = 1 AND u.IsDeleted = 0 THEN 0 ELSE 1 END,
                                        up.IsDefault DESC,
                                        up.PhoneId ASC
                           ) AS RowNumber
                    FROM UserPhones up
                    INNER JOIN Users u ON u.UserId = up.UserId
                )
                DELETE FROM UserPhones
                WHERE PhoneId IN (SELECT PhoneId FROM RankedPhones WHERE RowNumber > 1);

                ;WITH MissingDefaults AS (
                    SELECT up.UserId, MIN(up.PhoneId) AS PhoneId
                    FROM UserPhones up
                    WHERE NOT EXISTS (
                        SELECT 1 FROM UserPhones d
                        WHERE d.UserId = up.UserId AND d.IsDefault = 1
                    )
                    GROUP BY up.UserId
                )
                UPDATE up
                SET up.IsDefault = 1
                FROM UserPhones up
                INNER JOIN MissingDefaults md ON md.PhoneId = up.PhoneId;
                """);

            // حماية إضافية لبيئات قد تحتوي مستندات مكررة لنفس المزوّد والنوع.
            migrationBuilder.Sql("""
                ;WITH RankedDocuments AS (
                    SELECT DocumentId,
                           ROW_NUMBER() OVER (
                               PARTITION BY ProviderId, Type
                               ORDER BY CASE Status
                                            WHEN 'Approved' THEN 0
                                            WHEN 'Pending' THEN 1
                                            WHEN 'ReUploadRequired' THEN 2
                                            WHEN 'Rejected' THEN 3
                                            ELSE 4
                                        END,
                                        DocumentId ASC
                           ) AS RowNumber
                    FROM ProviderDocuments
                )
                DELETE FROM ProviderDocuments
                WHERE DocumentId IN (SELECT DocumentId FROM RankedDocuments WHERE RowNumber > 1);
                """);

            migrationBuilder.CreateIndex(
                name: "IX_UserPhones_PhoneNumber",
                table: "UserPhones",
                column: "PhoneNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProviderDocuments_ProviderId_Type",
                table: "ProviderDocuments",
                columns: new[] { "ProviderId", "Type" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserPhones_PhoneNumber",
                table: "UserPhones");

            migrationBuilder.DropIndex(
                name: "IX_ProviderDocuments_ProviderId_Type",
                table: "ProviderDocuments");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderDocuments_ProviderId",
                table: "ProviderDocuments",
                column: "ProviderId");
        }
    }
}
