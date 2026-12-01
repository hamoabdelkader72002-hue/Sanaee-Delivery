using Core.Domain.Time;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Infrastructure.Persistence.Outbox;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Persistence.Services
{
    /// <summary>
    /// يحفظ الإشعار في Outbox قاعدة البيانات داخل نفس نطاق العمل،
    /// ثم تتولى خدمة خلفية إرساله ومحاولة إعادة إرساله عند الفشل.
    /// </summary>
    public class NotificationService(
        IUnitOfWork unitOfWork,
        ILogger<NotificationService> logger) : INotificationService
    {
        public Task SendPushAsync(int UserId, string Title, string Message)
            => EnqueueAsync(UserId, Title, Message);

        public Task SendPushNotificationAsync(int userId, string Title, string Message)
            => EnqueueAsync(userId, Title, Message);

        private async Task EnqueueAsync(int userId, string title, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return;

            var notification = new NotificationOutboxMessage
            {
                UserId = userId,
                Title = string.IsNullOrWhiteSpace(title) ? "إشعار" : title.Trim(),
                Message = message.Trim(),
                CreatedAtUtc = SystemClock.UtcNow
            };

            try
            {
                await unitOfWork.Repository<NotificationOutboxMessage>()
                    .AddAsync(notification, CancellationToken.None);

                await unitOfWork.CompleteAsync(CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "تعذّر حفظ الإشعار في Outbox للمستخدم {UserId}. يجب مراجعة اتصال قاعدة البيانات.",
                    userId);
                throw;
            }
        }
    }
}
