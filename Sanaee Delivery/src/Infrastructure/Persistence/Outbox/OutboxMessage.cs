namespace Infrastructure.Persistence.Outbox
{
    /// <summary>
    /// حدث مجال محفوظ داخل نفس معاملة البيانات، ثم يُنفّذ لاحقًا خارج الطلب.
    /// هذا يمنع فقدان الإشعارات أو التدقيق إذا فشل الحفظ بعد إرسال الحدث.
    /// </summary>
    public sealed class OutboxMessage
    {
        public long Id { get; set; }

        /// <summary>اسم النوع الكامل مع اسم التجميعة لاستعادة الحدث عند المعالجة.</summary>
        public string EventType { get; set; } = string.Empty;

        /// <summary>الحدث مُسلسلًا بصيغة JSON.</summary>
        public string Payload { get; set; } = string.Empty;

        public DateTime OccurredAtUtc { get; set; }

        public DateTime? ProcessedAtUtc { get; set; }

        public DateTime? NextAttemptAtUtc { get; set; }

        public int AttemptCount { get; set; }

        public string? LastError { get; set; }

        /// <summary>يُرفع بعد استنفاد المحاولات حتى لا يدور المعالج على نفس الحدث للأبد.</summary>
        public bool IsDeadLettered { get; set; }
    }
}
