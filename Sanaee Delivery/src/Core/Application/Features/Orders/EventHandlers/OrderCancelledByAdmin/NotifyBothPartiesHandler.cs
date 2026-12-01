using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Models;
using Core.Application.Resources;
using Core.Domain.Entities;
using Domain.Events;
using MediatR;

namespace Core.Application.Features.Orders.EventHandlers.OrderCancelledByAdmin
{
    public class NotifyBothPartiesHandler
        : INotificationHandler<DomainEventNotification<OrderCancelledByAdminEvent>>
    {
        private readonly INotificationService _notificationService;
        private readonly IUnitOfWork _unitOfWork;

        public NotifyBothPartiesHandler(
            INotificationService notificationService,
            IUnitOfWork unitOfWork)
        {
            _notificationService = notificationService;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(
            DomainEventNotification<OrderCancelledByAdminEvent> notification,
            CancellationToken cancellationToken)
        {
            var domainEvent = notification.DomainEvent;
            var orderId = domainEvent.OrderID;

            await _notificationService.SendPushAsync(
                UserId: domainEvent.UserId,
                Title: UserMessages.OrderCancelledTitle,
                Message: UserMessages.OrderCancelledByAdminMessage(orderId));

            if (!domainEvent.ProviderId.HasValue)
                return;

            // الحدث يحمل ProviderId (رقم المزوّد) وليس UserId.
            var provider = await _unitOfWork.Repository<Provider>()
                .GetByIdAsync(domainEvent.ProviderId.Value, cancellationToken);

            if (provider is null)
                return;

            await _notificationService.SendPushAsync(
                UserId: provider.UserId,
                Title: UserMessages.OrderCancelledTitle,
                Message: UserMessages.OrderCancelledByAdminMessage(orderId));
        }
    }
}
