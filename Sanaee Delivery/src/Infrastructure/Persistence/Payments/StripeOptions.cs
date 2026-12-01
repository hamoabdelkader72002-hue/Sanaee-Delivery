namespace Infrastructure.Persistence.Payments
{
    /// <summary>
    /// إعدادات Stripe تُقرأ من appsettings.json تحت القسم Stripe.
    /// SecretKey وWebhookSecret لا يجب حفظهما في المستودع أو مشاركتهما مع العميل.
    /// </summary>
    public sealed class StripeOptions
    {
        public const string SectionName = "Stripe";

        public string SecretKey { get; set; } = string.Empty;
        public string PublishableKey { get; set; } = string.Empty;
        public string WebhookSecret { get; set; } = string.Empty;

        /// <summary>عملة Stripe بصيغة ISO مثل egp أو usd.</summary>
        public string Currency { get; set; } = "egp";

        /// <summary>
        /// عدد الوحدات الصغيرة في الوحدة الكبيرة. للجنيه المصري 100 قرش.
        /// العملات ذات الخانتين مثل USD/EGP تستخدم 100، والين الياباني يستخدم 1.
        /// </summary>
        public int AmountMultiplier { get; set; } = 100;
    }
}
