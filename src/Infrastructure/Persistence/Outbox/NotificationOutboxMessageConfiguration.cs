using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Outbox
{
    public sealed class NotificationOutboxMessageConfiguration
        : IEntityTypeConfiguration<NotificationOutboxMessage>
    {
        public void Configure(EntityTypeBuilder<NotificationOutboxMessage> builder)
        {
            builder.ToTable("NotificationOutboxMessages");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Title)
                .HasMaxLength(250)
                .IsRequired();

            builder.Property(x => x.Message)
                .HasColumnType("nvarchar(max)")
                .IsRequired();

            builder.Property(x => x.LastError)
                .HasMaxLength(4000);

            // فهرس المعالجة: الرسائل غير المعالجة وغير المنقولة إلى Dead Letter
            // والجاهزة للمحاولة الآن.
            builder.HasIndex(x => new
                {
                    x.ProcessedAtUtc,
                    x.NextAttemptAtUtc,
                    x.IsDeadLettered
                })
                .HasDatabaseName("IX_NotificationOutboxMessages_Pending");

            builder.HasIndex(x => x.UserId)
                .HasDatabaseName("IX_NotificationOutboxMessages_UserId");
        }
    }
}
