using Microsoft.AspNetCore.SignalR;
using MediatR;
using API.Hubs;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Models;
using Core.Application.Features.Messages.Dtos;
using Core.Domain.Entities;
using Core.Domain.Events;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Messages.EventHandlers
{
    public class MessageSentSignalRHandler : INotificationHandler<DomainEventNotification<MessageSentDomainEvent>>
    {
        private readonly IHubContext<ChatHub> _hubContext;
        private readonly IUnitOfWork _unitOfWork;

        public MessageSentSignalRHandler(
            IHubContext<ChatHub> hubContext,
            IUnitOfWork unitOfWork)
        {
            _hubContext = hubContext;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(DomainEventNotification<MessageSentDomainEvent> notification, CancellationToken cancellationToken)
        {
            var message = notification.DomainEvent;

            // الحدث يأتي من Outbox بعد نجاح الحفظ، لذلك يمكن قراءة رقم الرسالة
            // واسم المرسل من قاعدة البيانات باستخدام المفتاح الثابت MessageKey.
            var messageInfo = await FindMessageInfoAsync(message, cancellationToken);

            // احتياطي للرسائل القديمة التي قد يكون حدثها بلا MessageKey.
            var sender = messageInfo is null
                ? await _unitOfWork.Repository<User>()
                    .GetByIdAsync(message.SenderId, cancellationToken)
                : null;

            // إرسال الرسالة لحظياً لأطراف المحادثة الموجودين أونلاين
            await _hubContext.Clients.Group(ChatHub.OrderGroupName(message.OrderId))
                .SendAsync(
                    "ReceiveMessage",
                    new MessageDto(
                        message,
                        messageInfo?.SenderFirstName ?? sender?.FirstName,
                        messageInfo?.SenderLastName ?? sender?.LastName,
                        messageInfo?.Id,
                        messageInfo?.MessageKey),
                    cancellationToken);
        }

        private async Task<MessageInfo?> FindMessageInfoAsync(
            MessageSentDomainEvent message,
            CancellationToken cancellationToken)
        {
            var query = _unitOfWork.Repository<Message>()
                .GetQueryable()
                .AsNoTracking();

            if (message.MessageKey != Guid.Empty)
            {
                return await query
                    .Where(item => item.MessageKey == message.MessageKey)
                    .Select(item => new MessageInfo(
                        item.Id,
                        item.MessageKey,
                        item.Sender.FirstName,
                        item.Sender.LastName))
                    .FirstOrDefaultAsync(cancellationToken);
            }

            // أحداث Outbox القديمة لا تحتوي على MessageKey. نطابقها ببيانات
            // الرسالة نفسها حتى لا تفقد الرسالة رقمها في البث اللحظي.
            return await query
                .Where(item =>
                    item.OrderId == message.OrderId &&
                    item.SenderId == message.SenderId &&
                    item.RecipientId == message.RecipientId &&
                    item.SentAt == message.SentAt &&
                    item.Type == message.Type &&
                    item.Content == message.Content &&
                    item.AttachmentUrl == message.AttachmentUrl)
                .OrderByDescending(item => item.Id)
                .Select(item => new MessageInfo(
                    item.Id,
                    item.MessageKey,
                    item.Sender.FirstName,
                    item.Sender.LastName))
                .FirstOrDefaultAsync(cancellationToken);
        }

        private sealed record MessageInfo(
            int Id,
            Guid MessageKey,
            string SenderFirstName,
            string SenderLastName);
    }
}
