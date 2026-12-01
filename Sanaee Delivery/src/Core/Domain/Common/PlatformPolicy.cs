namespace Core.Domain.Common
{
    /// <summary>
    /// سياسات المنصة المالية الموحّدة (عمولة، صلاحية رمز التحقق النقدي...).
    /// القيم ليست ثابتة داخل الكود؛ تُحمّل من إعدادات PlatformPolicy عند بدء
    /// التطبيق، مع قيم افتراضية آمنة للاختبارات والاستخدام المباشر.
    /// </summary>
    public static class PlatformPolicy
    {
        private static PlatformPolicyOptions _options = new();

        /// <summary>عمولة المنصة من قيمة كل طلب. القيمة الافتراضية 10%.</summary>
        public static decimal CommissionRate => _options.CommissionRate;

        /// <summary>عدد ساعات صلاحية رمز تأكيد التحصيل النقدي.</summary>
        public static int CashOtpLifetimeHours => _options.CashOtpLifetimeHours;

        /// <summary>أقصى عدد محاولات لإدخال رمز التحقق.</summary>
        public static int CashOtpMaxAttempts => _options.CashOtpMaxAttempts;

        /// <summary>هل يُسمح برصيد سالب للمزوّد عند الاسترداد؟</summary>
        public static bool AllowNegativeProviderBalanceOnRefund =>
            _options.AllowNegativeProviderBalanceOnRefund;

        /// <summary>تهيئة السياسة مرة واحدة عند بدء التطبيق من إعدادات المنصة.</summary>
        public static void Configure(PlatformPolicyOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);

            if (options.CommissionRate < 0m || options.CommissionRate >= 1m)
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    "PlatformPolicy:CommissionRate must be between 0 and 1.");

            if (options.CashOtpLifetimeHours <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    "PlatformPolicy:CashOtpLifetimeHours must be greater than zero.");

            if (options.CashOtpMaxAttempts <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    "PlatformPolicy:CashOtpMaxAttempts must be greater than zero.");

            // نسخة مستقلة حتى لا تتغيّر السياسة بتعديل الكائن الأصلي بعد التهيئة.
            _options = new PlatformPolicyOptions
            {
                CommissionRate = options.CommissionRate,
                CashOtpLifetimeHours = options.CashOtpLifetimeHours,
                CashOtpMaxAttempts = options.CashOtpMaxAttempts,
                AllowNegativeProviderBalanceOnRefund = options.AllowNegativeProviderBalanceOnRefund
            };
        }

        public static decimal CommissionFor(decimal amount)
            => Money.Round(amount * CommissionRate);

        public static decimal ProviderShareFor(decimal amount)
            => Money.Round(amount - CommissionFor(amount));
    }
}
