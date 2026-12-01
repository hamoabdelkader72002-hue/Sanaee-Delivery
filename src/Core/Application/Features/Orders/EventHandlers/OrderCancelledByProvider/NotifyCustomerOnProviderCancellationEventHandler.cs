using Core.Application.Common.Contracts;
using Core.Application.Common.Models;
using Core.Application.Resources;
using Core.Domain.Events;
using MediatR;

namespace Core.Application.Features.Orders.EventHandlers.OrderCancelledByProvider
{
    public class NotifyCustomerOnProviderCancellationEventHandler
        : INotificationHandler<DomainEventNotification<OrderCancelledByProviderEvent>>
    {
        private readonly INotificationService _notificationService;

        public NotifyCustomerOnProviderCancellationEventHandler(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        public async Task Handle(
            DomainEventNotification<OrderCancelledByProviderEvent> notification,
            CancellationToken cancellationToken)
        {
            var domainEvent = notification.DomainEvent;

            await _notificationService.SendPushNotificationAsync(
                userId: domainEvent.UserId,
                Title: UserMessages.ProviderCancellationTitle,
                Message: UserMessages.ProviderCancellationMessage(domainEvent.OrderId));
        }
    }
}
