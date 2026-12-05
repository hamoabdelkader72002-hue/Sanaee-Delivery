
using Core.Domain.Enums;

namespace Core.Domain.Entities
{
    public class Provider
    {
        public int ProviderId { get; set; }
        public string EncryptedNationalNumber { get; set; } = string.Empty;
        public string NationalNumberHash { get; set; } = string.Empty;
        public string NationalNumberLast4 { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }


        public int UserId { get; set; }
        public User User { get; set; } = null!;


        public ICollection<ApplicationHistory> ApplicationHistories { get; set; } = new List<ApplicationHistory>();
        public ICollection<ProviderDocument> ProviderDocuments { get; set; } = new List<ProviderDocument>();
        public ICollection<ProviderCategory> ProviderCategories { get; set; } = new List<ProviderCategory>();

        public bool Verified => IsVerified();

        /// <summary>
        /// المستندات الأساسية للتوثيق: الرقم القومي والفيش وتصريح العمل العام.
        /// تصاريح العمل المرتبطة بتصنيفات معيّنة لا تدخل في حساب التوثيق.
        /// </summary>
        private IEnumerable<ProviderDocument> CoreDocuments =>
            ProviderDocuments.Where(d => d.CategoryId == null);

        public bool IsVerified()
        {
            var coreDocuments = CoreDocuments.ToList();
            if (coreDocuments.Count < 3) return false;

            foreach (var pd in coreDocuments)
            {
                if (pd.Status != DocumentStatus.Approved) return false;
            }
            return true;
        }

        /// <summary>
        /// هل لدى المزوّد تصريح عمل معتمد لهذا التصنيف؟
        /// التصنيفات الجديدة تملك مستند تصريح خاصًا بها (Pending/Approved/Rejected)،
        /// بينما التصنيفات القديمة التي أُنشئت قبل هذا الشرط تعتمد على تصريح العمل العام المعتمد.
        /// </summary>
        public bool HasApprovedWorkPermitFor(int categoryId)
        {
            var categoryPermits = ProviderDocuments
                .Where(d => d.Type == DocumentType.WorkPermit && d.CategoryId == categoryId)
                .ToList();

            if (categoryPermits.Count > 0)
                return categoryPermits.Any(d => d.Status == DocumentStatus.Approved);

            return ProviderDocuments.Any(d =>
                d.Type == DocumentType.WorkPermit &&
                d.CategoryId == null &&
                d.Status == DocumentStatus.Approved);
        }

        /// <summary>
        /// حالة طلب الانضمام مشتقّة من مستندات المزوّد، وليست حالة يدوية منفصلة:
        /// أي مستند مرفوض = رفض، وأي مستند يحتاج إعادة رفع/منتهي أو نقص في المستندات المطلوبة = مطلوب إجراء،
        /// ثم لا يُعتمد الطلب إلا إذا اكتملت المستندات وكلها مقبولة. غير ذلك = قيد المراجعة.
        /// </summary>
        public ApplicationStatus GetApplicationStatus()
        {
            // حالة طلب الانضمام تُحسب من المستندات الأساسية فقط؛
            // رفض تصريح عمل خاص بتصنيف لا يعني رفض طلب انضمام المزوّد.
            var coreDocuments = CoreDocuments.ToList();

            if (coreDocuments.Any(d => d.Status == DocumentStatus.Rejected))
                return ApplicationStatus.Rejected;

            if (coreDocuments.Any(d =>
                    d.Status == DocumentStatus.ReUploadRequired ||
                    d.Status == DocumentStatus.Expired))
                return ApplicationStatus.ActionRequired;

            if (IsVerified())
                return ApplicationStatus.Approved;

            if (coreDocuments.Count < 3)
                return ApplicationStatus.ActionRequired;

            return ApplicationStatus.Pending;
        }
    }
}
