using Core.Domain.Time;
using Core.Application.Common.Contracts.Persistence;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Common.Services
{
    /// <summary>
    /// يربط حالة طلب انضمام المزوّد بحالة مستنداته.
    /// لا تُكتب حالة الطلب يدويًا بعد الآن: أي تغيير في مستند يُعيد حساب الحالة،
    /// ويُضاف سجل جديد فقط عندما تتغيّر الحالة الفعلية للطلب.
    /// </summary>
    public class ProviderApplicationWorkflowService(IUnitOfWork unitOfWork)
    {
        /// <summary>يعيد حالة طلب الانضمام الحالية المشتقّة من مستندات المزوّد.</summary>
        public ApplicationStatus ResolveStatus(Provider provider) => provider.GetApplicationStatus();

        /// <summary>
        /// إنشاء أول سجل حالة لطلب انضمام جديد. يُستخدم من إنشاء المزوّد فقط،
        /// وبقية السجلات تُنشأ عبر SyncStatusAsync حتى لا تتعارض الحالة مع المستندات.
        /// </summary>
        public static ApplicationHistory CreateInitialHistory(Provider provider, User user)
        {
            var status = provider.GetApplicationStatus();

            return new ApplicationHistory
            {
                Status = status,
                Notes = NoteFor(status),
                ChangedAt = SystemClock.UtcNow,
                User = user
            };
        }

        /// <summary>
        /// يزامن سجل طلب الانضمام مع الحالة المشتقّة من المستندات.
        /// يعيد السجل الجديد إذا تغيّرت الحالة، أو null إذا كانت الحالة مطابقة لآخر سجل.
        /// </summary>
        public async Task<ApplicationHistory?> SyncStatusAsync(
            Provider provider,
            int changedBy,
            CancellationToken cts)
        {
            var status = ResolveStatus(provider);

            var latestStatus = await unitOfWork.Repository<ApplicationHistory>()
                .GetQueryable()
                .AsNoTracking()
                .Where(h => h.ProviderId == provider.ProviderId)
                .OrderByDescending(h => h.ChangedAt)
                .ThenByDescending(h => h.HistoryId)
                .Select(h => (ApplicationStatus?)h.Status)
                .FirstOrDefaultAsync(cts);

            if (latestStatus == status)
                return null;

            var history = new ApplicationHistory
            {
                Status = status,
                Notes = NoteFor(status),
                ChangedAt = SystemClock.UtcNow,
                ProviderId = provider.ProviderId,
                ChangedBy = changedBy
            };

            await unitOfWork.Repository<ApplicationHistory>().AddAsync(history, cts);
            return history;
        }

        public static string NoteFor(ApplicationStatus status) => status switch
        {
            ApplicationStatus.Approved =>
                "تم اعتماد طلب الانضمام تلقائيًا بعد قبول جميع المستندات المطلوبة.",
            ApplicationStatus.Rejected =>
                "تم رفض طلب الانضمام تلقائيًا لوجود مستند مرفوض.",
            ApplicationStatus.ActionRequired =>
                "طلب الانضمام يحتاج إجراءً من المزوّد: استكمال أو إعادة رفع المستندات المطلوبة.",
            _ =>
                "طلب الانضمام قيد المراجعة بانتظار مراجعة المستندات."
        };
    }
}
