namespace Core.Domain.Enums
{
    public enum PaymentStatus
    {
        Pending = 1,    // بانتظار الدفع / التحصيل النقدي
        Success = 2,    // تم تأكيد الدفع
        Failed = 3,     // فشل الدفع
        Refunded = 4,   // تم استرداد المبلغ
        Disputed = 5    // اعتراض العميل على تحصيل نقدي
    }
}
