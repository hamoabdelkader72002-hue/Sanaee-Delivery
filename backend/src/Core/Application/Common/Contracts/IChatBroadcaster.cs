namespace Core.Application.Common.Contracts
{
    /// <summary>
    /// بث أحداث المحادثة اللحظية دون جعل طبقة التطبيق تعتمد على SignalR مباشرة.
    /// </summary>
    public interface IChatBroadcaster
    {
        Task MessagesReadAsync(
            int orderId,
            int senderId,
            IReadOnlyList<int> messageIds,
            IReadOnlyList<Guid> messageKeys,
            DateTime readAt,
            CancellationToken cts);
    }
}
