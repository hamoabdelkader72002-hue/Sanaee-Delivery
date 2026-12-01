using Core.Domain.Time;
using System.Text.Json;
using Core.Domain.Common;
using Core.Domain.Events;
using Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Infrastructure.Persistence.Interceptors
{
    /// <summary>
    /// يحوّل أحداث الكيانات إلى صفوف Outbox داخل نفس SaveChanges.
    /// لا يُنشر أي حدث قبل نجاح الحفظ، وبالتالي لا تصل إشعارات أو تدقيق
    /// عن تغيير لم يُحفظ أصلًا.
    /// عند فشل الحفظ تُستعاد الأحداث وتُزال صفوف Outbox المضافة، حتى لا تُفقد
    /// الأحداث ولا تُحفظ مرتين عند إعادة المحاولة.
    /// </summary>
    public sealed class OutboxInterceptor : SaveChangesInterceptor
    {
        private readonly List<(BaseEntity Entity, List<IDomainEvent> Events)> _clearedEvents = new();
        private readonly List<OutboxMessage> _addedMessages = new();

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            ResetTracking();
            AddOutboxMessages(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData,
            InterceptionResult<int> result)
        {
            ResetTracking();
            AddOutboxMessages(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override int SavedChanges(
            SaveChangesCompletedEventData eventData,
            int result)
        {
            ResetTracking();
            return base.SavedChanges(eventData, result);
        }

        public override ValueTask<int> SavedChangesAsync(
            SaveChangesCompletedEventData eventData,
            int result,
            CancellationToken cancellationToken = default)
        {
            ResetTracking();
            return base.SavedChangesAsync(eventData, result, cancellationToken);
        }

        public override void SaveChangesFailed(DbContextErrorEventData eventData)
        {
            RestoreAfterFailure(eventData.Context);
            base.SaveChangesFailed(eventData);
        }

        public override Task SaveChangesFailedAsync(
            DbContextErrorEventData eventData,
            CancellationToken cancellationToken = default)
        {
            RestoreAfterFailure(eventData.Context);
            return base.SaveChangesFailedAsync(eventData, cancellationToken);
        }

        private void ResetTracking()
        {
            _clearedEvents.Clear();
            _addedMessages.Clear();
        }

        private void RestoreAfterFailure(DbContext? context)
        {
            if (context is not null)
            {
                foreach (var (entity, events) in _clearedEvents)
                {
                    entity.RestoreDomainEvents(events);
                }

                foreach (var message in _addedMessages)
                {
                    var entry = context.Entry(message);

                    if (entry.State == EntityState.Added)
                        entry.State = EntityState.Detached;
                }
            }

            ResetTracking();
        }

        private void AddOutboxMessages(DbContext? context)
        {
            if (context is null)
                return;

            var entities = context.ChangeTracker
                .Entries<BaseEntity>()
                .Where(entry => entry.Entity.DomainEvents.Count > 0)
                .Select(entry => entry.Entity)
                .ToList();

            if (entities.Count == 0)
                return;

            var domainEvents = new List<IDomainEvent>();

            foreach (var entity in entities)
            {
                var events = entity.DomainEvents.ToList();
                _clearedEvents.Add((entity, events));
                domainEvents.AddRange(events);
            }

            // تُمسح الآن، وتُستعاد تلقائيًا في SaveChangesFailed إذا فشل الحفظ.
            entities.ForEach(entity => entity.ClearDomainEvents());

            var now = SystemClock.UtcNow;

            foreach (var domainEvent in domainEvents)
            {
                var eventType = domainEvent.GetType();
                var payload = JsonSerializer.Serialize(domainEvent, eventType, OutboxSerialization.Options);

                var message = new OutboxMessage
                {
                    EventType = eventType.AssemblyQualifiedName
                        ?? throw new InvalidOperationException(
                            $"تعذّر تحديد اسم نوع الحدث {eventType.FullName}."),
                    Payload = payload,
                    OccurredAtUtc = now
                };

                context.Set<OutboxMessage>().Add(message);
                _addedMessages.Add(message);
            }
        }
    }
}
