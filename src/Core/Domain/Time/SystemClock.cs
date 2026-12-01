namespace Core.Domain.Time
{
    /// <summary>
    /// مصدر مركزي للوقت الحالي. يستخدم TimeProvider.System افتراضيًا،
    /// ويمكن استبداله في الاختبارات بـ FakeTimeProvider.
    /// </summary>
    public static class SystemClock
    {
        private static TimeProvider _provider = TimeProvider.System;

        public static TimeProvider Provider
        {
            get => _provider;
            set => _provider = value ?? throw new ArgumentNullException(nameof(value));
        }

        public static DateTime UtcNow => Provider.GetUtcNow().UtcDateTime;

        public static DateTimeOffset UtcNowOffset => Provider.GetUtcNow();

        public static void Reset() => _provider = TimeProvider.System;
    }
}
