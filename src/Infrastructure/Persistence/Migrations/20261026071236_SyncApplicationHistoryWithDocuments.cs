using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SyncApplicationHistoryWithDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // تصحيح السجلات القديمة لتطابق حالة المستندات الحالية:
            // أي مستند مرفوض = مرفوض، وأي مستند يحتاج إعادة رفع/منتهي أو نقص في
            // المستندات المطلوبة = مطلوب إجراء، ولا يُعتمد الطلب إلا إذا كانت
            // المستندات المطلوبة مكتملة وكلها مقبولة.
            migrationBuilder.Sql(
                """
                DECLARE @AdminId int = (
                    SELECT TOP (1) UserId
                    FROM Users
                    WHERE [Type] = N'Admin' AND IsDeleted = 0
                    ORDER BY UserId
                );

                ;WITH DocumentState AS (
                    SELECT
                        p.ProviderId,
                        COUNT(d.DocumentId) AS DocumentCount,
                        SUM(CASE WHEN d.[Status] = N'Rejected' THEN 1 ELSE 0 END) AS RejectedCount,
                        SUM(CASE WHEN d.[Status] IN (N'ReUploadRequired', N'Expired') THEN 1 ELSE 0 END) AS ActionRequiredCount,
                        SUM(CASE WHEN d.[Status] = N'Approved' THEN 1 ELSE 0 END) AS ApprovedCount
                    FROM Providers p
                    LEFT JOIN ProviderDocuments d ON d.ProviderId = p.ProviderId
                    GROUP BY p.ProviderId
                ),
                Resolved AS (
                    SELECT
                        ProviderId,
                        CASE
                            WHEN RejectedCount > 0 THEN N'Rejected'
                            WHEN ActionRequiredCount > 0 OR DocumentCount < 3 THEN N'ActionRequired'
                            WHEN ApprovedCount = DocumentCount AND DocumentCount >= 3 THEN N'Approved'
                            ELSE N'Pending'
                        END AS [Status]
                    FROM DocumentState
                ),
                LatestHistory AS (
                    SELECT
                        ah.HistoryId,
                        ah.ProviderId,
                        ah.[Status],
                        ah.Notes,
                        ah.ChangedAt,
                        ah.ChangedBy,
                        ROW_NUMBER() OVER (
                            PARTITION BY ah.ProviderId
                            ORDER BY ah.ChangedAt DESC, ah.HistoryId DESC
                        ) AS RowNumber
                    FROM ApplicationHistories ah
                )
                UPDATE lh
                SET
                    lh.[Status] = r.[Status],
                    lh.Notes = CASE r.[Status]
                        WHEN N'Approved' THEN N'تم اعتماد طلب الانضمام تلقائيًا بعد قبول جميع المستندات المطلوبة.'
                        WHEN N'Rejected' THEN N'تم رفض طلب الانضمام تلقائيًا لوجود مستند مرفوض.'
                        WHEN N'ActionRequired' THEN N'طلب الانضمام يحتاج إجراءً من المزوّد: استكمال أو إعادة رفع المستندات المطلوبة.'
                        ELSE N'طلب الانضمام قيد المراجعة بانتظار مراجعة المستندات.'
                    END,
                    lh.ChangedAt = SYSUTCDATETIME(),
                    lh.ChangedBy = ISNULL(@AdminId, lh.ChangedBy)
                FROM LatestHistory lh
                INNER JOIN Resolved r ON r.ProviderId = lh.ProviderId
                WHERE lh.RowNumber = 1
                  AND lh.[Status] <> r.[Status];

                ;WITH DocumentState AS (
                    SELECT
                        p.ProviderId,
                        COUNT(d.DocumentId) AS DocumentCount,
                        SUM(CASE WHEN d.[Status] = N'Rejected' THEN 1 ELSE 0 END) AS RejectedCount,
                        SUM(CASE WHEN d.[Status] IN (N'ReUploadRequired', N'Expired') THEN 1 ELSE 0 END) AS ActionRequiredCount,
                        SUM(CASE WHEN d.[Status] = N'Approved' THEN 1 ELSE 0 END) AS ApprovedCount
                    FROM Providers p
                    LEFT JOIN ProviderDocuments d ON d.ProviderId = p.ProviderId
                    GROUP BY p.ProviderId
                ),
                Resolved AS (
                    SELECT
                        ProviderId,
                        CASE
                            WHEN RejectedCount > 0 THEN N'Rejected'
                            WHEN ActionRequiredCount > 0 OR DocumentCount < 3 THEN N'ActionRequired'
                            WHEN ApprovedCount = DocumentCount AND DocumentCount >= 3 THEN N'Approved'
                            ELSE N'Pending'
                        END AS [Status]
                    FROM DocumentState
                )
                INSERT INTO ApplicationHistories ([Status], Notes, ChangedAt, ProviderId, ChangedBy)
                SELECT
                    r.[Status],
                    CASE r.[Status]
                        WHEN N'Approved' THEN N'تم اعتماد طلب الانضمام تلقائيًا بعد قبول جميع المستندات المطلوبة.'
                        WHEN N'Rejected' THEN N'تم رفض طلب الانضمام تلقائيًا لوجود مستند مرفوض.'
                        WHEN N'ActionRequired' THEN N'طلب الانضمام يحتاج إجراءً من المزوّد: استكمال أو إعادة رفع المستندات المطلوبة.'
                        ELSE N'طلب الانضمام قيد المراجعة بانتظار مراجعة المستندات.'
                    END,
                    SYSUTCDATETIME(),
                    r.ProviderId,
                    ISNULL(@AdminId, p.UserId)
                FROM Resolved r
                INNER JOIN Providers p ON p.ProviderId = r.ProviderId
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM ApplicationHistories ah
                    WHERE ah.ProviderId = r.ProviderId
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // تصحيح بيانات فقط؛ لا توجد عملية عكسية آمنة لأن الحالات السابقة غير محفوظة.
        }
    }
}
