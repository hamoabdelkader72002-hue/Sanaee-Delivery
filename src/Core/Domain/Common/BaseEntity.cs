namespace Core.Domain.Common
{
    public abstract class BaseEntity
    {
        public int Id { get; set; }
        private readonly List<IDomainEvent> _domainEvents = [];

        public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

        // Add Event
        protected void AddDomainEvent(IDomainEvent domainEvent)
        {
            _domainEvents.Add(domainEvent);
        }

        // Remove Events after firing
        public void ClearDomainEvents()
        {
            _domainEvents.Clear();
        }

        /// <summary>
        /// يعيد الأحداث بعد فشل الحفظ حتى لا تُفقد عند إعادة المحاولة.
        /// </summary>
        public void RestoreDomainEvents(IEnumerable<IDomainEvent> domainEvents)
        {
            _domainEvents.AddRange(domainEvents);
        }
    }
}
