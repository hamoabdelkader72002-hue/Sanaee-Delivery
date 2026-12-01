
using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.Config
{
    public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
    {
        public void Configure(EntityTypeBuilder<AuditLog> builder)
        {
            // الاسم القديم AduitLogs كان خطأ إملائيًا. الاسم الصحيح هو AuditLogs.
            builder.ToTable("AuditLogs");

            builder.HasKey(al => al.LogId);

            builder.Property(al => al.Reason).HasMaxLength(500);

            builder.HasOne(al => al.PerformedBy)
                   .WithMany()
                   .HasForeignKey(al => al.PerformedById)
                   .OnDelete(DeleteBehavior.Restrict);

            // فهارس تغطي الترتيب الزمني والفلاتر الأكثر استخدامًا في شاشة التدقيق.
            builder.HasIndex(al => al.PerformedById)
                   .HasDatabaseName("IX_AuditLogs_PerformedById");

            builder.HasIndex(al => al.CreatedDate)
                   .HasDatabaseName("IX_AuditLogs_CreatedDate");

            builder.HasIndex(al => new { al.EntityName, al.Action, al.IsSelfAction })
                   .HasDatabaseName("IX_AuditLogs_EntityName_Action_IsSelfAction");
        }
    }
}
