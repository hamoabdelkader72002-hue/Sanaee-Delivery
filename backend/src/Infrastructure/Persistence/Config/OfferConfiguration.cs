using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class OfferConfiguration : IEntityTypeConfiguration<Offer>
    {
        public void Configure(EntityTypeBuilder<Offer> builder)
        {
            builder.HasKey(o => o.Id);

            builder.Property(o => o.LaborCost).HasColumnType("decimal(18,2)");
            builder.Property(o => o.MaterialCost).HasColumnType("decimal(18,2)");
            builder.Property(o => o.Notes).HasMaxLength(500);

            builder.HasOne(o => o.Order)
                   .WithMany(ord => ord.Offers)
                   .HasForeignKey(o => o.OrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(o => o.Provider)
                   .WithMany()
                   .HasForeignKey(o => o.ProviderId)
                   .OnDelete(DeleteBehavior.Restrict);

            // عرض واحد فقط غير ملغى/مرفوض لكل (طلب، مزوّد).
            // الفلتر يسمح بإعادة التقديم بعد الرفض أو الإلغاء.
            builder.HasIndex(o => new { o.OrderId, o.ProviderId })
                   .IsUnique()
                   .HasFilter("[Status] <> N'Cancelled' AND [Status] <> N'Rejected' AND [Status] <> N'Expired'")
                   .HasDatabaseName("UX_Offers_OrderId_ProviderId_NonCancelledRejected");

            // يظهر العرض المقبول دائمًا، والعرض المعلّق ما دامت صلاحيته سارية.
            builder.HasQueryFilter
                (
                    o =>
                        o.Status == OfferStatus.Accepted ||
                        (o.Status == OfferStatus.Pending &&
                         (o.ExpiresAt == null || o.ExpiresAt > DateTime.UtcNow))
                );
        }
    }
}