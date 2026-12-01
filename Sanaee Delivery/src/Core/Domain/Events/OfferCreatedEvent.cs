using Core.Domain.Common;

namespace Domain.Events
{
    /// <summary>
    /// بيانات الحدث أولية فقط حتى يمكن تخزينه في Outbox دون كيانات EF.
    /// </summary>
    public record OfferCreatedEvent(
        int OrderId,
        int UserId,
        int ProviderId) : IDomainEvent;
}
