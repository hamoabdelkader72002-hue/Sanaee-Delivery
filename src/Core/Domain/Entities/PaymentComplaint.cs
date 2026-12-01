using Core.Domain.Enums;
using Core.Domain.Exceptions;
using Core.Domain.Time;

namespace Core.Domain.Entities
{
    /// <summary>
    /// شكوى إدارية على دفعة نقدية بعد تأكيد التحصيل.
    /// لا تُغيّر حالة الدفع ولا تُحرّك أي رصيد؛ الغرض منها التوثيق والمتابعة فقط.
    /// </summary>
    public class PaymentComplaint
    {
        public int ComplaintId { get; private set; }

        public int PaymentId { get; private set; }
        public Payment Payment { get; set; } = null!;

        public int UserId { get; private set; }
        public User User { get; set; } = null!;

        public string Reason { get; private set; } = string.Empty;
        public PaymentComplaintStatus Status { get; private set; } = PaymentComplaintStatus.Open;
        public DateTime CreatedAt { get; private set; } = SystemClock.UtcNow;

        public DateTime? ResolvedAt { get; private set; }
        public int? ResolvedByUserId { get; private set; }
        public User? ResolvedByUser { get; set; }
        public string? ResolutionNote { get; private set; }

        protected PaymentComplaint() { }

        public PaymentComplaint(int paymentId, int userId, string reason)
        {
            if (paymentId <= 0)
                throw new DomainException("معرّف الدفعة غير صالح.");

            if (userId <= 0)
                throw new DomainException("معرّف المستخدم غير صالح.");

            if (string.IsNullOrWhiteSpace(reason))
                throw new DomainException("سبب الشكوى مطلوب.");

            PaymentId = paymentId;
            UserId = userId;
            Reason = reason.Trim();
            CreatedAt = SystemClock.UtcNow;
            Status = PaymentComplaintStatus.Open;
        }

        public void Resolve(int adminId, string? note)
        {
            if (adminId <= 0)
                throw new DomainException("معرّف الإداري غير صالح.");

            if (Status == PaymentComplaintStatus.Resolved)
                return;

            Status = PaymentComplaintStatus.Resolved;
            ResolvedAt = SystemClock.UtcNow;
            ResolvedByUserId = adminId;
            ResolutionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        }
    }
}