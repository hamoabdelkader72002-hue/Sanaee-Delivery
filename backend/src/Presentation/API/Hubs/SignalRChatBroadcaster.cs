using Core.Application.Common.Contracts;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs
{
    /// <summary>
    /// تنفيذ بث أحداث المحادثة عبر SignalR.
    /// يبث حالة القراءة إلى مجموعة الطلب فقط.
    /// </summary>
    public sealed class SignalRChatBroadcaster(IHubContext<ChatHub> hubContext)
        : IChatBroadcaster
    {
        public Task MessagesReadAsync(
            int orderId,
            int senderId,
            IReadOnlyList<int> messageIds,
            IReadOnlyList<Guid> messageKeys,
            DateTime readAt,
            CancellationToken cts)
        {
            return hubContext.Clients
                .Group(ChatHub.OrderGroupName(orderId))
                .SendAsync(
                    "MessagesRead",
                    new
                    {
                        orderId,
                        senderId,
                        messageIds,
                        messageKeys,
                        readAt
                    },
                    cts);
        }
    }
}
