using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Models;
using Core.Application.Resources;
using Core.Domain.Entities;
using Core.Domain.Events;
using Domain.Events;
using MediatR;

namespace Core.Application.Features.Orders.EventHandlers.OrderCancelledByCustomer
{
    public class NotifyProviderOnCustomerCancellationEventHandler
        : INotificationHandler<DomainEventNotification<OrderCancelledByCustomerEvent>>
    {
        private readonly INotificationService _notificationService;
        private readonly IUnitOfWork _unitOfWork;

        public NotifyProviderOnCustomerCancellationEventHandler(
            INotificationService notificationService,
            IUnitOfWork unitOfWork)
        {
            _notificationService = notificationService;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(
            DomainEventNotification<OrderCancelledByCustomerEvent> notification,
            CancellationToken cancellationToken)
        {
            var domainEvent = notification.DomainEvent;

            if (!domainEvent.ProviderId.HasValue)
                return;

            // الحدث يحمل ProviderId (رقم المزوّد) وليس UserId، لذلك نحوّله قبل الإرسال.
            var provider = await _unitOfWork.Repository<Provider>()
                .GetByIdAsync(domainEvent.ProviderId.Value, cancellationToken);

            if (provider is null)
                return;

            await _notificationService.SendPushNotificationAsync(
                userId: provider.UserId,
                Title: UserMessages.OrderCancelledTitle,
                Message: UserMessages.OrderCancelledByCustomerMessage(domainEvent.OrderId));
        }
    }
}
