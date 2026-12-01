using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Persistence.Configurations
{
    public class MessageConfiguration : IEntityTypeConfiguration<Message>
    {
        public void Configure(EntityTypeBuilder<Message> builder)
        {
            builder.HasKey(m => m.Id);

            // مفتاح عام ثابت للرسالة يُستخدم في البث اللحظي.
            builder.Property(m => m.MessageKey).IsRequired();
            builder.HasIndex(m => m.MessageKey).IsUnique();

            builder.Property(m => m.Content).HasMaxLength(2000);

            builder.HasOne(m => m.Order)
                   .WithMany(o => o.Messages)
                   .HasForeignKey(m => m.OrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(m => m.Sender)
                   .WithMany()
                   .HasForeignKey(m => m.SenderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(m => new { m.OrderId, m.SentAt })
                   .HasDatabaseName("IX_Messages_OrderId_SentAt");
        }
    }
}
