using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Models;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Domain.Events;
using MediatR;
using Microsoft.EntityFrameworkCore;


namespace Core.Application.Features.Orders.EventHandlers.OrderCancelledByAdmin
{
    public class AuditLogHandler : INotificationHandler<DomainEventNotification<OrderCancelledByAdminEvent>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditContext? _auditContext;

        public AuditLogHandler(
            IUnitOfWork unitOfWork,
            IAuditContext? auditContext = null)
        {
            _unitOfWork = unitOfWork;
            _auditContext = auditContext;
        }

        public async Task Handle(
            DomainEventNotification<OrderCancelledByAdminEvent> notification,
            CancellationToken cancellationToken)
        {
            var domainEvent = notification.DomainEvent;

            // الـ Outbox يضمن At-Least-Once؛ نمنع تكرار سجل التدقيق عند إعادة المحاولة.
            var alreadyLogged = await _unitOfWork.Repository<AuditLog>()
                .GetQueryable()
                .AnyAsync(
                    log => log.EntityName == EntityName.Order &&
                           log.EntityId == domainEvent.OrderID &&
                           log.Action == ActionType.Canellation,
                    cancellationToken);

            if (alreadyLogged)
                return;

            var reason = await _unitOfWork.Repository<CancelationReason>()
                .GetByIdAsync(domainEvent.ReasonId, cancellationToken);

            var reasonText = string.IsNullOrWhiteSpace(reason?.Text)
                ? "سبب الإلغاء غير محدد"
                : reason.Text;

            var explicitActorId = domainEvent.AdminId ?? _auditContext?.ActorId;
            var performedById = explicitActorId ?? domainEvent.UserId;

            var log = new AuditLog
            {
                EntityName = EntityName.Order,
                Action = ActionType.Canellation,
                EntityId = domainEvent.OrderID,
                Reason = reasonText,
                CreatedDate = SystemClock.UtcNow,
                PerformedById = performedById,
                IsSelfAction = explicitActorId is null,
                IpAddress = domainEvent.IpAddress,
                UserAgent = domainEvent.UserAgent
            }.WithRequestContext(_auditContext);

            await _unitOfWork.Repository<AuditLog>().AddAsync(log, cancellationToken);
            await _unitOfWork.CompleteAsync(cancellationToken);
        }
    }
}
