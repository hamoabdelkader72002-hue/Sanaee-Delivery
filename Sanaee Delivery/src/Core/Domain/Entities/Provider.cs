
using Core.Domain.Enums;

namespace Core.Domain.Entities
{
    public class Provider
    {
        public int ProviderId { get; set; }
        public string NationalNumber { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }


        public int UserId { get; set; }
        public User User { get; set; } = null!;


        public ICollection<ApplicationHistory> ApplicationHistories { get; set; } = new List<ApplicationHistory>();
        public ICollection<ProviderDocument> ProviderDocuments { get; set; } = new List<ProviderDocument>();
        public ICollection<ProviderCategory> ProviderCategories { get; set; } = new List<ProviderCategory>();

        public bool Verified => IsVerified();

        public bool IsVerified()
        {
            if (ProviderDocuments.Count < 3) return false;
            
            foreach(var pd in ProviderDocuments)
            {
                if (pd.Status != DocumentStatus.Approved) return false;
            }
            return true;
        }

        /// <summary>
        /// حالة طلب الانضمام مشتقّة من مستندات المزوّد، وليست حالة يدوية منفصلة:
        /// أي مستند مرفوض = رفض، وأي مستند يحتاج إعادة رفع/منتهي أو نقص في المستندات المطلوبة = مطلوب إجراء،
        /// ثم لا يُعتمد الطلب إلا إذا اكتملت المستندات وكلها مقبولة. غير ذلك = قيد المراجعة.
        /// </summary>
        public ApplicationStatus GetApplicationStatus()
        {
            if (ProviderDocuments.Any(d => d.Status == DocumentStatus.Rejected))
                return ApplicationStatus.Rejected;

            if (ProviderDocuments.Any(d =>
                    d.Status == DocumentStatus.ReUploadRequired ||
                    d.Status == DocumentStatus.Expired))
                return ApplicationStatus.ActionRequired;

            if (IsVerified())
                return ApplicationStatus.Approved;

            if (ProviderDocuments.Count < 3)
                return ApplicationStatus.ActionRequired;

            return ApplicationStatus.Pending;
        }
    }
}
