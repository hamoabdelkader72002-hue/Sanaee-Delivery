using Application.Common.Contracts;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Resources;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Core.Application.Features.Messages.Commands.MarkAsRead
{
    public class MarkAsReadCommandHandler(
        IUnitOfWork unitOfWork,
        IChatBroadcaster chatBroadcaster,
        ICurrentUserService currentUser,
        ILogger<MarkAsReadCommandHandler> logger) : IRequestHandler<MarkAsReadCommand>
    {
        public async Task Handle(MarkAsReadCommand request, CancellationToken cts)
        {
            var participants = await unitOfWork.Repository<Order>()
                        .GetQueryable()
                        .Where(o => o.Id == request.OrderId)
                        .Select(o => new
                        {
                            o.UserId,
                            ProviderUserId = o.Offer != null ? (int?)o.Offer.Provider.UserId : null
                        })
                        .FirstOrDefaultAsync(cts)
                        ?? throw new NotFoundException(nameof(Order), request.OrderId);

            var userId = currentUser.GetRequiredUserId();
            if (!currentUser.IsInRole(nameof(UserType.Admin)) &&
                participants.UserId != userId &&
                participants.ProviderUserId != userId)
                throw new NotFoundException(nameof(Order), request.OrderId);

            var messages = await unitOfWork.Repository<Message>()
                                           .GetQueryable()
                                           .Where(m => m.ReadAt == null
                                                    && m.SenderId == request.SenderId
                                                    && m.OrderId == request.OrderId)
                                           .ToListAsync(cts);

            if (messages.Count == 0)
                throw new NotFoundException(ErrorMessages.OrderNoMessagesToRead);

            // نفس التوقيت لكل الرسائل حتى يظهر كعلامة قراءة واحدة لدى العميل.
            var readAt = SystemClock.UtcNow;
            foreach (var m in messages)
                m.MarkAsRead(readAt);

            await unitOfWork.CompleteAsync(cts);

            try
            {
                await chatBroadcaster.MessagesReadAsync(
                    request.OrderId,
                    request.SenderId,
                    messages.Select(m => m.Id).ToArray(),
                    messages.Select(m => m.MessageKey).ToArray(),
                    readAt,
                    cts);
            }
            catch (Exception ex)
            {
                // حالة القراءة محفوظة بالفعل، لذلك لا نفشل طلب HTTP بسبب بث لحظي.
                logger.LogWarning(
                    ex,
                    "تعذّر بث حالة القراءة للطلب {OrderId}.",
                    request.OrderId);
            }
        }
    }
}
