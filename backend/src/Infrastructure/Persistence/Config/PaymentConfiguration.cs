using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace Infrastructure.Persistence.Configurations
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.HasKey(p => p.PaymentId);

            builder.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            builder.Property(p => p.CommissionRate).HasColumnType("decimal(9,6)");
            builder.Property(p => p.CommissionAmount).HasColumnType("decimal(18,2)");
            builder.Property(p => p.ProviderShareAmount).HasColumnType("decimal(18,2)");
            builder.Property(p => p.TransactionReference).HasMaxLength(100);
            builder.Property(p => p.IdempotencyKey).HasMaxLength(100);
            builder.Property(p => p.CashOtpCode).HasMaxLength(10);
            builder.Property(p => p.DisputeReason).HasMaxLength(500);
            builder.Property(p => p.ResolutionNote).HasMaxLength(500);
            builder.Property(p => p.ExternalPaymentId).HasMaxLength(100);
            builder.Property(p => p.ExternalRefundId).HasMaxLength(100);

            builder.Property(p => p.RowVersion)
                   .IsRowVersion();

            // فهارس بحث عادية بجانب الفهارس الفريدة المفلترة.
            builder.HasIndex(p => p.UserId)
                   .HasDatabaseName("IX_Payments_UserId");

            builder.HasIndex(p => p.OrderId)
                   .HasDatabaseName("IX_Payments_OrderId");

            builder.HasIndex(p => new { p.Status, p.CreatedAt })
                   .HasDatabaseName("IX_Payments_Status_CreatedAt");

            // منع وجود أكثر من دفعة مفتوحة لنفس الطلب في نفس الوقت.
            // الدفعة المفتوحة هي Pending أو Success أو Disputed.
            builder.HasIndex(p => p.OrderId)
                   .IsUnique()
                   .HasFilter("[OrderId] IS NOT NULL AND [Type] = N'OrderPayment' AND [Status] IN (N'Pending', N'Success', N'Disputed')")
                   .HasDatabaseName("UX_Payments_OrderId_OpenOrderPayment");

            // نفس مفتاح Idempotency لنفس المستخدم لا يُنشئ دفعة ثانية.
            builder.HasIndex(p => new { p.UserId, p.IdempotencyKey })
                   .IsUnique()
                   .HasFilter("[IdempotencyKey] IS NOT NULL")
                   .HasDatabaseName("UX_Payments_UserId_IdempotencyKey");

            // كل PaymentIntent مرتبط بدفعة داخلية واحدة فقط.
            builder.HasIndex(p => p.ExternalPaymentId)
                   .IsUnique()
                   .HasFilter("[ExternalPaymentId] IS NOT NULL")
                   .HasDatabaseName("UX_Payments_ExternalPaymentId");

            builder.HasOne(p => p.User)
                   .WithMany(u => u.Payments)
                   .HasForeignKey(p => p.UserId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.Order)
                   .WithMany(o => o.Payments)
                   .HasForeignKey(p => p.OrderId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}