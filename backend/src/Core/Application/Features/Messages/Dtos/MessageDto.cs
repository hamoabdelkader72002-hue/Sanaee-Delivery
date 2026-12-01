

using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Events;

namespace Core.Application.Features.Messages.Dtos
{
    public class MessageDto
    {
        public MessageDto(Message message)
        {
            MessageId = message.Id;
            MessageKey = message.MessageKey;
            Content = message.Content;
            Type = message.Type;
            AttachmentUrl = message.AttachmentUrl;
            SentAt = message.SentAt;
            IsSystemMessage = message.IsSystemMessage;
            SenderId = message.SenderId;
            FirstName = message.Sender.FirstName;
            LastName = message.Sender.LastName;
            OrderId = message.OrderId;
        }

        /// <summary>
        /// يستخدمه معالج SignalR بعد قراءة الحدث من Outbox، حيث لا يوجد كيان Message محمّل.
        /// </summary>
        public MessageDto(
            MessageSentDomainEvent message,
            string? senderFirstName,
            string? senderLastName,
            int? messageId,
            Guid? messageKey = null)
        {
            MessageId = messageId;
            MessageKey = messageKey ?? message.MessageKey;
            Content = message.Content;
            Type = message.Type;
            AttachmentUrl = message.AttachmentUrl;
            SentAt = message.SentAt;
            IsSystemMessage = message.IsSystemMessage;
            SenderId = message.SenderId;
            FirstName = senderFirstName ?? string.Empty;
            LastName = senderLastName ?? string.Empty;
            OrderId = message.OrderId;
        }

        public int? MessageId { get; private set; }
        public Guid MessageKey { get; private set; }
        public string? Content { get; private set; }
        public MessageType Type { get; private set; }
        public string? AttachmentUrl { get; private set; }
        public DateTime SentAt { get; private set; }
        public bool IsSystemMessage { get; private set; }


        public int SenderId { get; private set; }
        public string FirstName { get; private set; } = string.Empty;
        public string LastName { get; private set; } = string.Empty;

        public int OrderId { get; private set; }
    }
}
