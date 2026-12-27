namespace Core.Application.Common.Settings
{
    /// <summary>
    /// إعدادات قفل الحساب بعد محاولات دخول فاشلة متتالية.
    /// تعيش في طبقة Application لأن معالج تسجيل الدخول هو من يستهلكها،
    /// بينما تُربط من الإعدادات (Auth:Lockout) في طبقة Infrastructure.
    /// </summary>
    public sealed class AuthLockoutSettings
    {
        public const string SectionName = "Auth:Lockout";

        public int MaxFailedAttempts { get; set; } = 5;
        public int LockoutMinutes { get; set; } = 15;
    }
}
