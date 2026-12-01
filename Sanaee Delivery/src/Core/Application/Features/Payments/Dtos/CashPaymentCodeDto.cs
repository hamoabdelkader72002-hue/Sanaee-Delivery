namespace Core.Application.Features.Payments.Dtos
{
    /// <summary>رمز تأكيد التحصيل النقدي الذي يعرضه العميل للفني.</summary>
    public class CashPaymentCodeDto
    {
        public int PaymentId { get; set; }
        public string Code { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
    }
}
