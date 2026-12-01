using Core.Domain.Common;
using Core.Domain.Enums;

namespace Core.Domain.Events
{
    /// <summary>
    /// حدث قابل للتسلسل داخل Outbox. لا يحمل كيان Message نفسه
    /// حتى لا يعتمد نجاح المعالجة على وجود Nav Properties محمّلة.
    /// </summary>
    public record MessageSentDomainEvent(
        Guid MessageKey,
        int OrderId,
        int SenderId,
        int RecipientId,
        string? Content,
        MessageType Type,
        string? AttachmentUrl,
        DateTime SentAt,
        bool IsSystemMessage) : IDomainEvent;
}
