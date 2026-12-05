using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Config
{
    public class ProviderConfiguration : IEntityTypeConfiguration<Provider>
    {
        public void Configure(EntityTypeBuilder<Provider> builder)
        {
            builder.HasKey(p => p.ProviderId);

            builder.HasIndex(p => p.NationalNumberHash).IsUnique();

            builder.Property(p => p.NationalNumberHash).HasMaxLength(64);
            builder.Property(p => p.EncryptedNationalNumber).HasMaxLength(200).IsRequired();
            builder.Property(p => p.NationalNumberLast4).HasMaxLength(4).IsRequired();

        }
    }
}
