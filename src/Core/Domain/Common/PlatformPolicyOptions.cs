namespace Core.Domain.Common
{
    /// <summary>
    /// إعدادات سياسة المنصة المالية والتشغيلية. تُقرأ من appsettings.json
    /// تحت القسم PlatformPolicy، ثم تُمرّر إلى PlatformPolicy عند بدء التطبيق.
    /// </summary>
    public sealed class PlatformPolicyOptions
    {
        public const string SectionName = "PlatformPolicy";

        /// <summary>نسبة عمولة المنصة من قيمة كل طلب. القيمة 0.10 تعني 10%.</summary>
        public decimal CommissionRate { get; set; } = 0.10m;

        /// <summary>عدد ساعات صلاحية رمز تأكيد التحصيل النقدي.</summary>
        public int CashOtpLifetimeHours { get; set; } = 24;

        /// <summary>أقصى عدد محاولات لإدخال رمز التحقق النقدي.</summary>
        public int CashOtpMaxAttempts { get; set; } = 5;

        /// <summary>
        /// عند الاسترداد، هل يُسمح بأن يصبح رصيد محفظة المزوّد سالبًا إذا كان
        /// قد سحب أرباحه بالفعل؟ القيمة الافتراضية true حتى لا يتعطّل استرداد
        /// حق العميل، ويظهر الرصيد السالب كدين على المزوّد في تقرير المطابقة.
        /// </summary>
        public bool AllowNegativeProviderBalanceOnRefund { get; set; } = true;
    }
}
