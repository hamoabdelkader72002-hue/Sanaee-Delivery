using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class OrderAmendmentConfiguration : IEntityTypeConfiguration<OrderAmendment>
    {
        public void Configure(EntityTypeBuilder<OrderAmendment> builder)
        {
            builder.HasKey(a => a.AmendmentId);

            builder.Property(a => a.OldAmount).HasColumnType("decimal(18,2)");
            builder.Property(a => a.NewAmount).HasColumnType("decimal(18,2)");
            builder.Property(a => a.LaborCost).HasColumnType("decimal(18,2)");
            builder.Property(a => a.MaterialCost).HasColumnType("decimal(18,2)");

            builder.Property(a => a.Reason).HasMaxLength(500).IsRequired();
            builder.Property(a => a.Photos).HasMaxLength(2000);
            builder.Property(a => a.ResponseNote).HasMaxLength(500);

            builder.Property(a => a.RowVersion)
                   .IsRowVersion();

            builder.HasIndex(a => new { a.OrderId, a.Status })
                   .HasDatabaseName("IX_OrderAmendments_OrderId_Status");

            // طلب تعديل معلّق واحد فقط لكل طلب، حتى لو وصل طلبا إنشاء في نفس اللحظة.
            builder.HasIndex(a => a.OrderId)
                   .IsUnique()
                   .HasFilter("[Status] = N'Pending'")
                   .HasDatabaseName("UX_OrderAmendments_OrderId_Pending");

            builder.HasOne(a => a.Order)
                   .WithMany()
                   .HasForeignKey(a => a.OrderId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
