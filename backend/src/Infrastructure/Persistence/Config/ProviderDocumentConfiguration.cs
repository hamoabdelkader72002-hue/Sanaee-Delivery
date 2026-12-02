using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Persistence.Configurations
{
    public class ProviderDocumentConfiguration : IEntityTypeConfiguration<ProviderDocument>
    {
        public void Configure(EntityTypeBuilder<ProviderDocument> builder)
        {
            builder.HasKey(d => d.DocumentId);

            builder.Property(d => d.DocumentUrl).HasMaxLength(500).IsRequired();

            // المستندات الأساسية (CategoryId = NULL): مستند واحد فقط من كل نوع لكل مزوّد.
            builder.HasIndex(d => new { d.ProviderId, d.Type })
                   .IsUnique()
                   .HasFilter("[CategoryId] IS NULL");

            // تصاريح العمل الخاصة بالتصنيفات (CategoryId != NULL): تصريح واحد لكل تصنيف.
            builder.HasIndex(d => new { d.ProviderId, d.Type, d.CategoryId })
                   .IsUnique()
                   .HasFilter("[CategoryId] IS NOT NULL");

            builder.HasOne(d => d.Provider)
                   .WithMany(p => p.ProviderDocuments)
                   .HasForeignKey(d => d.ProviderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(d => d.Category)
                   .WithMany()
                   .HasForeignKey(d => d.CategoryId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(h => h.User)
                   .WithMany()
                   .HasForeignKey(h => h.ChangedBy)
                   .OnDelete(DeleteBehavior.Restrict);

            // ملاحظة: لا يوجد فلتر عام على ProviderDocument — كان يخفي نصف المستندات عن بعض المسارات
            // (تحديث الحالة/القراءة بالمعرّف/حساب التوثيق). التصفية تتم صراحةً داخل كل معالج:
            //   appoved/     → Status == Approved
            //   notapproved/ → Status != Approved
        }
    }
}