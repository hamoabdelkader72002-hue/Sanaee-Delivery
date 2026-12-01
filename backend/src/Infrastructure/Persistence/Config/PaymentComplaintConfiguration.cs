using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Config
{
    public class PaymentComplaintConfiguration : IEntityTypeConfiguration<PaymentComplaint>
    {
        public void Configure(EntityTypeBuilder<PaymentComplaint> builder)
        {
            builder.HasKey(c => c.ComplaintId);

            builder.Property(c => c.Reason)
                .IsRequired()
                .HasMaxLength(1000);

            builder.Property(c => c.ResolutionNote)
                .HasMaxLength(1000);

            builder.HasOne(c => c.Payment)
                .WithMany()
                .HasForeignKey(c => c.PaymentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.ResolvedByUser)
                .WithMany()
                .HasForeignKey(c => c.ResolvedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(c => new { c.PaymentId, c.Status });
        }
    }
}