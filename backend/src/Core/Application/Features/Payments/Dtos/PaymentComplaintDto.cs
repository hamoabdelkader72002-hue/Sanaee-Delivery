using Core.Domain.Enums;

namespace Core.Application.Features.Payments.Dtos
{
    /// <summary>شكوى إدارية على دفعة نقدية بعد تأكيد التحصيل.</summary>
    public class PaymentComplaintDto
    {
        public int ComplaintId { get; set; }
        public int PaymentId { get; set; }
        public int? OrderId { get; set; }
        public decimal PaymentAmount { get; set; }

        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;

        public string Reason { get; set; } = string.Empty;
        public PaymentComplaintStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }

        public DateTime? ResolvedAt { get; set; }
        public int? ResolvedByUserId { get; set; }
        public string? ResolvedByName { get; set; }
        public string? ResolutionNote { get; set; }
    }
}