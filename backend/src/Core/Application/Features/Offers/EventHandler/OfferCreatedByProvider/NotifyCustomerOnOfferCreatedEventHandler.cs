using Core.Application.Common.Contracts;
using Core.Application.Common.Models;
using Core.Application.Resources;
using Domain.Events;
using MediatR;

namespace Application.Features.Offers.EventHandler.OfferCreatedByProvider
{
    public class NotifyCustomerOnOfferCreatedEventHandler
        : INotificationHandler<DomainEventNotification<OfferCreatedEvent>>
    {
        private readonly INotificationService _notificationService;

        public NotifyCustomerOnOfferCreatedEventHandler(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }
        public async Task Handle(DomainEventNotification<OfferCreatedEvent> notification, CancellationToken cancellationToken)
        {
            var domainEvent = notification.DomainEvent;

            await _notificationService.SendPushNotificationAsync(
                    userId: domainEvent.UserId,
                    Title: UserMessages.OfferCreatedTitle,
                    Message: UserMessages.OfferCreatedMessage(domainEvent.OrderId)
                );
        }
    }
}
