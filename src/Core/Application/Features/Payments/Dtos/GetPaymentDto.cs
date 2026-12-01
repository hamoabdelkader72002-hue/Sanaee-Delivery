using Core.Domain.Time;
using Core.Domain.Enums;

namespace Core.Application.Features.Payments.Dtos
{
    public class GetPaymentDto
    {
        public int PaymentId { get; set; }
        public decimal Amount { get; set; }
        public PaymentMethod Method { get;  set; }
        public PaymentStatus Status { get; set; }
        public PaymentType Type { get; set; }
        public string TransactionReference { get; set; } = string.Empty;
        public DateTime? PaidAt { get; set; }
        public DateTime CreatedAt { get; set; } = SystemClock.UtcNow;


        public int UserId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;


        public int? OrderId { get;  set; }

        // ===== التحصيل النقدي =====
        public DateTime? CashOtpExpiresAt { get; set; }
        public int CashOtpAttempts { get; set; }

        // ===== التسوية المالية =====
        public DateTime? SettledAt { get; set; }

        // ===== بوابة الدفع الخارجية =====
        public string? ExternalPaymentId { get; set; }
        public string? ExternalRefundId { get; set; }

        // ===== الاسترداد =====
        public DateTime? RefundedAt { get; set; }

        // ===== النزاعات =====
        public DateTime? DisputedAt { get; set; }
        public string? DisputeReason { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public string? ResolutionNote { get; set; }
    }
}
