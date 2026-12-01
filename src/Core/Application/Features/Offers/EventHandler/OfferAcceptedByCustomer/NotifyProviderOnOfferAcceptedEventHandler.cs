using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Models;
using Core.Application.Resources;
using Core.Domain.Entities;
using Core.Domain.Events;
using MediatR;

namespace Application.Features.Offers.EventHandler.OfferAcceptedByCustomer
{
    public class NotifyProviderOnOfferAcceptedEventHandler
        : INotificationHandler<DomainEventNotification<OfferAcceptedEvent>>
    {
        private readonly INotificationService _notificationService;
        private readonly IUnitOfWork _unitOfWork;

        public NotifyProviderOnOfferAcceptedEventHandler(
            INotificationService notificationService,
            IUnitOfWork unitOfWork)
        {
            _notificationService = notificationService;
            _unitOfWork = unitOfWork;
        }
        public async Task Handle(DomainEventNotification<OfferAcceptedEvent> notification, CancellationToken cancellationToken)
        {
            var domainEvent = notification.DomainEvent;

            // الحدث يحمل ProviderId (رقم كيان المزوّد) وليس UserId.
            var provider = await _unitOfWork.Repository<Provider>()
                .GetByIdAsync(domainEvent.ProviderId, cancellationToken);

            if (provider is null)
                return;

            await _notificationService.SendPushNotificationAsync(
                    userId: provider.UserId,
                    Title: UserMessages.OfferAcceptedTitle,
                    Message: UserMessages.OfferAcceptedMessage(domainEvent.OfferId)
                );
        }
    }
}
