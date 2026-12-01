using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Seed
{
    /// <summary>
    /// Seed idempotent للبيانات المرجعية الأساسية. لا يضيف شيئًا إذا كانت موجودة.
    /// </summary>
    public sealed class LookupDataSeeder : IDataSeeder
    {
        public async Task SeedAsync(AppDbContext context, CancellationToken cancellationToken)
        {
            if (await context.CancelationReasons.AnyAsync(cancellationToken))
                return;

            context.CancelationReasons.AddRange(
                new CancelationReason
                {
                    Text = "تأخر المزوّد عن الموعد",
                    ApplicableTo = UserType.Provider
                },
                new CancelationReason
                {
                    Text = "تغيير الموعد من العميل",
                    ApplicableTo = UserType.Customer
                });

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
