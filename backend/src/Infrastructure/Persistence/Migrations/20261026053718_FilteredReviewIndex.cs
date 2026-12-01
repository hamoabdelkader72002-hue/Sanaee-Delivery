using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FilteredReviewIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_OrderId_ReviewerId",
                table: "Reviews");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_OrderId_ReviewerId",
                table: "Reviews",
                columns: new[] { "OrderId", "ReviewerId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            // إعادة احتساب تقييمات المستخدمين من التقييمات النشطة الحالية.
            migrationBuilder.Sql(
                """
                UPDATE u
                SET TotalReviewCount = ISNULL(x.ReviewCount, 0),
                    AverageRating = ISNULL(x.AverageRating, CAST(0 AS real))
                FROM Users u
                LEFT JOIN (
                    SELECT RevieweeId,
                           COUNT(*) AS ReviewCount,
                           CAST(AVG(CAST(Rating AS decimal(9, 2))) AS real) AS AverageRating
                    FROM Reviews
                    WHERE IsDeleted = 0
                    GROUP BY RevieweeId
                ) x ON x.RevieweeId = u.UserId;
                """);

            // مزامنة أعلام المراجعة على الطلبات مع التقييمات النشطة.
            migrationBuilder.Sql(
                """
                UPDATE o
                SET IsClientReviewed = CASE WHEN EXISTS (
                        SELECT 1
                        FROM Reviews r
                        WHERE r.OrderId = o.Id
                          AND r.IsDeleted = 0
                          AND r.ReviewerId = o.UserId
                    ) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END,
                    IsProviderReviewed = CASE WHEN EXISTS (
                        SELECT 1
                        FROM Reviews r
                        INNER JOIN Offers f ON f.Id = o.AcceptedOfferId
                        INNER JOIN Providers p ON p.ProviderId = f.ProviderId
                        WHERE r.OrderId = o.Id
                          AND r.IsDeleted = 0
                          AND r.ReviewerId = p.UserId
                    ) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END
                FROM Orders o;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_OrderId_ReviewerId",
                table: "Reviews");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_OrderId_ReviewerId",
                table: "Reviews",
                columns: new[] { "OrderId", "ReviewerId" },
                unique: true);
        }
    }
}
