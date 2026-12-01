using Core.Domain.Common;
using Core.Domain.Time;
using Core.Domain.Enums;
using Core.Domain.Exceptions;

namespace Core.Domain.Entities
{
    /// <summary>
    /// طلب تعديل اتفاق الطلب: يقدّمه أحد الطرفين (عميل/مزوّد) ويوافق عليه الطرف الآخر.
    /// لا تتغير قيمة الاتفاق إلا بعد الموافقة.
    /// </summary>
    public class OrderAmendment
    {
        public int AmendmentId { get; private set; }

        public int OrderId { get; private set; }
        public Order Order { get; private set; } = null!;

        public decimal OldAmount { get; private set; }
        public decimal NewAmount { get; private set; }
        public decimal LaborCost { get; private set; }
        public decimal? MaterialCost { get; private set; }

        public string Reason { get; private set; } = string.Empty;
        public string? Photos { get; private set; }

        public AmendmentStatus Status { get; private set; } = AmendmentStatus.Pending;
        public AmendmentRequesterRole RequestedByRole { get; private set; }
        public int RequestedByUserId { get; private set; }
        public DateTime CreatedAt { get; private set; } = SystemClock.UtcNow;

        public DateTime? RespondedAt { get; private set; }
        public int? RespondedByUserId { get; private set; }
        public string? ResponseNote { get; private set; }

        /// <summary>
        /// يمنع معالجة نفس طلب التعديل مرتين عند وصول طلبين متزامنين.
        /// </summary>
        public byte[] RowVersion { get; private set; } = null!;

        protected OrderAmendment() { }

        public OrderAmendment(
            int orderId,
            decimal oldAmount,
            decimal laborCost,
            decimal? materialCost,
            string reason,
            string? photos,
            AmendmentRequesterRole requestedByRole,
            int requestedByUserId)
        {
            if (laborCost < 0)
                throw new DomainException("تكلفة العمل لا يمكن أن تكون سالبة.");

            if (materialCost is < 0)
                throw new DomainException("تكلفة المواد لا يمكن أن تكون سالبة.");

            laborCost = Money.Round(laborCost);
            materialCost = materialCost is null ? null : Money.Round(materialCost.Value);

            var newAmount = Money.Round(laborCost + (materialCost ?? 0));
            if (newAmount <= 0)
                throw new DomainException("قيمة الاتفاق الجديدة يجب أن تكون أكبر من صفر.");

            if (string.IsNullOrWhiteSpace(reason))
                throw new DomainException("يجب توضيح سبب تعديل الاتفاق.");

            OrderId = orderId;
            OldAmount = oldAmount;
            LaborCost = laborCost;
            MaterialCost = materialCost;
            NewAmount = newAmount;
            Reason = reason.Trim();
            Photos = string.IsNullOrWhiteSpace(photos) ? null : photos.Trim();
            RequestedByRole = requestedByRole;
            RequestedByUserId = requestedByUserId;
            Status = AmendmentStatus.Pending;
            CreatedAt = SystemClock.UtcNow;
        }

        public void Approve(int respondedByUserId, string? note)
        {
            EnsurePending();

            Status = AmendmentStatus.Approved;
            RespondedByUserId = respondedByUserId;
            ResponseNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            RespondedAt = SystemClock.UtcNow;
        }

        public void Reject(int respondedByUserId, string? note)
        {
            EnsurePending();

            Status = AmendmentStatus.Rejected;
            RespondedByUserId = respondedByUserId;
            ResponseNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            RespondedAt = SystemClock.UtcNow;
        }

        private void EnsurePending()
        {
            if (Status != AmendmentStatus.Pending)
                throw new DomainException("تمت معالجة طلب التعديل مسبقاً.");
        }
    }
}
