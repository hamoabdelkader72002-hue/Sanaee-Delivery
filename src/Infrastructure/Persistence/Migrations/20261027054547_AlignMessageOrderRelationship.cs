using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlignMessageOrderRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // بعض قواعد البيانات أزالت العمود يدويًا بالفعل، لذلك نجعل الحذف مشروطًا.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Messages_Orders_OrderId1')
BEGIN
    ALTER TABLE [Messages] DROP CONSTRAINT [FK_Messages_Orders_OrderId1];
END;

IF EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Messages_OrderId1'
      AND object_id = OBJECT_ID(N'[Messages]'))
BEGIN
    DROP INDEX [IX_Messages_OrderId1] ON [Messages];
END;

IF EXISTS (
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'[Messages]')
      AND name = N'OrderId1')
BEGIN
    ALTER TABLE [Messages] DROP COLUMN [OrderId1];
END;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF NOT EXISTS (
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'[Messages]')
      AND name = N'OrderId1')
BEGIN
    ALTER TABLE [Messages] ADD [OrderId1] int NULL;
END;

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Messages_OrderId1'
      AND object_id = OBJECT_ID(N'[Messages]'))
BEGIN
    CREATE INDEX [IX_Messages_OrderId1] ON [Messages] ([OrderId1]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Messages_Orders_OrderId1')
BEGIN
    ALTER TABLE [Messages] WITH CHECK ADD CONSTRAINT [FK_Messages_Orders_OrderId1]
        FOREIGN KEY ([OrderId1]) REFERENCES [Orders] ([Id]);
END;
");
        }
    }
}
