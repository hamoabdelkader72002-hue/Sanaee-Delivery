using Core.Domain.Enums;
using Core.Domain.Exceptions;

namespace Core.Domain.Entities
{
    public class ProviderDocument
    {
        public int DocumentId { get; set; }
        public DocumentType Type { get; set; }
        public DocumentStatus Status { get; private set; }
        public string DocumentUrl { get; set; } = string.Empty;


        public int ProviderId { get; set; }
        public Provider Provider { get; set; } = null!;


        /// <summary>
        /// التصنيف المرتبط بالمستند. يُستخدم حاليًا لتصاريح العمل الخاصة بكل تصنيف،
        /// ويكون null للمستندات الأساسية الثلاثة (الرقم القومي والفيش وتصريح العمل العام).
        /// </summary>
        public int? CategoryId { get; set; }
        public Category? Category { get; set; }


        public int? ChangedBy { get; set; }
        public User? User { get; set; }

        protected ProviderDocument() { }

        public static ProviderDocument Create(DocumentType type, string url, int providerId, int? categoryId = null)
        {
            return new ProviderDocument()
            {
                Type = type,
                Status = DocumentStatus.Pending,
                DocumentUrl = url,
                ProviderId = providerId,
                CategoryId = categoryId,
            };
        }


        public void Accept()
        {
            if (Status == DocumentStatus.Rejected ||
                Status == DocumentStatus.Expired ||
                Status == DocumentStatus.ReUploadRequired)
                throw new DomainException("لا يمكن قبول مستند في حالته الحالية.");

            if (Status == DocumentStatus.Approved) return;

            Status = DocumentStatus.Approved;
        }

        public void Reject()
        {
            if (Status == DocumentStatus.Rejected) return;
            Status = DocumentStatus.Rejected;
        }

        /// <summary>
        /// إعادة رفع مستند مرفوض/مطلوب إعادة رفعه/منتهي، أو تحديث رابط مستند
        /// ما زال قيد المراجعة. المستند المعتمد لا يُعدّل من جهة المزوّد.
        /// </summary>
        public void ReUpload(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new DomainException("رابط المستند مطلوب.");

            var normalizedUrl = url.Trim();

            if (normalizedUrl.Length > 500)
                throw new DomainException("رابط المستند لا يمكن أن يتجاوز 500 حرف.");

            if (Status == DocumentStatus.Approved)
                throw new DomainException("لا يمكن إعادة رفع مستند معتمد. تواصل مع الإدارة أولاً.");

            DocumentUrl = normalizedUrl;
            Status = DocumentStatus.Pending;
        }

        public void MarkAsExpired()
        {
            if (Status != DocumentStatus.Approved)
                throw new DomainException("لا يمكن تنفيذ هذه العملية على المستند في حالته الحالية.");

            if (Status == DocumentStatus.Expired) return;

            Status = DocumentStatus.Expired;
        }

        public void ReUploadRequired()
        {
            if (Status != DocumentStatus.Approved && Status != DocumentStatus.Pending)
                throw new DomainException("لا يمكن تنفيذ هذه العملية على المستند في حالته الحالية.");

            if (Status == DocumentStatus.ReUploadRequired) return;

            Status = DocumentStatus.ReUploadRequired;
        }
    }
}
