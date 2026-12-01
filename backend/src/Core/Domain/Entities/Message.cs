using Core.Domain.Time;
using Core.Domain.Enums;
using Core.Domain.Common;
using Core.Domain.Exceptions;
using Core.Domain.Events;

namespace Core.Domain.Entities
{
    public class Message : BaseEntity
    {
        /// <summary>
        /// مفتاح ثابت للرسالة يُنشأ قبل الحفظ، ويُستخدم في البث اللحظي
        /// حتى يستطيع العميل ربط الرسالة قبل معرفة رقم قاعدة البيانات.
        /// </summary>
        public Guid MessageKey { get; private set; } = Guid.CreateVersion7();

        public string? Content { get; private set; }
        public MessageType Type { get; private set; }
        public string? AttachmentUrl { get; private set; }
        public DateTime SentAt { get; private set; }
        public DateTime? ReadAt { get; private set; }
        public int? DurationInSeconds { get; private set; }


        public bool IsRead => ReadAt.HasValue;
        public bool IsSystemMessage { get; private set; }


        public int SenderId { get; private set; }
        public User Sender { get; private set; } = null!;

        public int RecipientId { get; private set; }
        public User Recipient { get; private set; } = null!;


        public int OrderId { get; private set; }
        public Order Order { get; private set; } = null!;

        private Message() { }


        // 1. إنشاء رسالة نصية
        public static Message CreateText(int senderId, int RecipientId, int orderId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                throw new DomainException("محتوى الرسالة النصية لا يمكن أن يكون فارغاً.");

            var message = new Message
            {
                SenderId = senderId,
                RecipientId = RecipientId,
                OrderId = orderId,
                Type = MessageType.Text,
                Content = content.Trim(),
                SentAt = SystemClock.UtcNow
            };

            message.RaiseSentEvent();

            return message;
        }

        // 2. إنشاء رسالة وسائط (صورة ، مستند)
        public static Message CreateMedia(int senderId, int RecipientId, int orderId, MessageType type, string attachmentUrl, string? caption = null)
        {
            if (type == MessageType.Text || type == MessageType.Location || type == MessageType.VoiceNote)
                throw new DomainException("نوع الوسائط غير صالح لهذه الدالة.");

            if (string.IsNullOrWhiteSpace(attachmentUrl))
                throw new DomainException("رابط المرفق مطلوب لرسائل الوسائط.");

            var message = new Message
            {
                SenderId = senderId,
                RecipientId = RecipientId,
                OrderId = orderId,
                Type = type,
                AttachmentUrl = attachmentUrl,
                Content = caption?.Trim(), // Optional caption
                SentAt = SystemClock.UtcNow
            };

            message.RaiseSentEvent();

            return message;
        }

        // 3. إنشاء رسالة موقع جغرافي
        public static Message CreateLocation(int senderId, int RecipientId, int orderId, double latitude, double longitude)
        {
            var message = new Message
            {
                SenderId = senderId,
                RecipientId = RecipientId,
                OrderId = orderId,
                Type = MessageType.Location,
                Content = $"{latitude},{longitude}",
                SentAt = SystemClock.UtcNow
            };

            message.RaiseSentEvent();

            return message;
        }


        // Factory Method متخصصة للرسائل الصوتية
        public static Message CreateVoiceNote(
            int senderId,
            int RecipientId,
            int orderId,
            string attachmentUrl,
            int durationInSeconds)
        {
            if (string.IsNullOrWhiteSpace(attachmentUrl))
                throw new DomainException("رابط التسجيل الصوتي مطلوب.");

            if (durationInSeconds <= 0)
                throw new DomainException("مدة التسجيل الصوتي يجب أن تكون أكبر من صفر.");

            var message = new Message
            {
                SenderId = senderId,
                RecipientId = RecipientId,
                OrderId = orderId,
                Type = MessageType.VoiceNote,
                AttachmentUrl = attachmentUrl,
                DurationInSeconds = durationInSeconds,
                SentAt = SystemClock.UtcNow
            };

            message.RaiseSentEvent();

            return message;
        }

        // دالة تحديث حالة القراءة
        public void MarkAsRead(DateTime? readAt = null)
        {
            if (ReadAt is null)
                ReadAt = readAt ?? SystemClock.UtcNow;
        }

        private void RaiseSentEvent()
        {
            AddDomainEvent(new MessageSentDomainEvent(
                MessageKey,
                OrderId,
                SenderId,
                RecipientId,
                Content,
                Type,
                AttachmentUrl,
                SentAt,
                IsSystemMessage));
        }

    }
}
