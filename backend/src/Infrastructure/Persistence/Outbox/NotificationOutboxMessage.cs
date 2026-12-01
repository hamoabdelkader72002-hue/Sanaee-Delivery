using Core.Domain.Time;
namespace Infrastructure.Persistence.Outbox
{
    /// <summary>
    /// إشعار محفوظ في قاعدة البيانات قبل محاولة إرساله.
    /// يضمن عدم فقدان الإشعارات عند إعادة تشغيل التطبيق، ويدعم إعادة المحاولة
    /// بتأخير متزايد ثم نقل الرسالة إلى Dead Letter بعد استنفاد المحاولات.
    /// </summary>
    public sealed class NotificationOutboxMessage
    {
        public long Id { get; set; }

        public int UserId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public DateTime CreatedAtUtc { get; set; } = SystemClock.UtcNow;

        public DateTime? ProcessedAtUtc { get; set; }

        public DateTime? NextAttemptAtUtc { get; set; }

        public int AttemptCount { get; set; }

        public string? LastError { get; set; }

        /// <summary>يُرفع بعد استنفاد المحاولات حتى لا يعيد المعالج المحاولة للأبد.</summary>
        public bool IsDeadLettered { get; set; }
    }
}
