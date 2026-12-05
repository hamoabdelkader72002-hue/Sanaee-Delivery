using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Config
{
    public class UserPhoneConfiguration : IEntityTypeConfiguration<UserPhone>
    {
        public void Configure(EntityTypeBuilder<UserPhone> builder)
        {
            builder.HasKey(p => p.PhoneId);

            builder.Property(p => p.EncryptedPhoneNumber).HasMaxLength(200).IsRequired();
            builder.Property(p => p.PhoneNumberHash).HasMaxLength(64).IsRequired();
            builder.Property(p => p.PhoneNumberLast4).HasMaxLength(4);

            // رقم الهاتف هوية اتصال عالمية؛ يمنع تكراره بين المستخدمين.
            builder.HasIndex(p => p.PhoneNumberHash)
                   .IsUnique()
                   .HasDatabaseName("UX_UserPhones_PhoneNumber");

            // هاتف افتراضي واحد فقط لكل مستخدم.
            builder.HasIndex(p => p.UserId)
                   .IsUnique()
                   .HasFilter("[IsDefault] = 1")
                   .HasDatabaseName("UX_UserPhones_UserId_Default");

            builder.HasOne(p => p.User)
                   .WithMany(u => u.Phones)
                   .HasForeignKey(p => p.UserId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}