using Core.Application.Common.Contracts;

namespace Sanaee.Delivery.UnitTests.Infrastructure;

/// <summary>
/// تسجيل الإشعارات في الذاكرة بدل إرسالها فعليًا.
/// </summary>
internal sealed class FakeNotificationService : INotificationService
{
    public List<SentNotification> Sent { get; } = new();

    public Task SendPushAsync(int UserId, string Title, string Message)
        => Send(UserId, Title, Message);

    public Task SendPushNotificationAsync(int userId, string Title, string Message)
        => Send(userId, Title, Message);

    private Task Send(int userId, string title, string message)
    {
        Sent.Add(new SentNotification(userId, title, message));
        return Task.CompletedTask;
    }
}

internal sealed record SentNotification(int UserId, string Title, string Message);
