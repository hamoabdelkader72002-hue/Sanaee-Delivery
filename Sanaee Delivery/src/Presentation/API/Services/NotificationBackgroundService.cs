using Core.Domain.Time;
using Core.Application.Common.Models;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Outbox;
using Infrastructure.Persistence.Services;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    /// <summary>
    /// يعالج إشعارات الـ Outbox المحفوظة في قاعدة البيانات.
    /// يعيد المحاولة بتأخير متزايد ثم ينقل الرسالة إلى Dead Letter بعد استنفاد المحاولات،
    /// لذلك لا تُفقد الإشعارات عند إعادة تشغيل التطبيق.
    /// </summary>
    public sealed class NotificationBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationBackgroundService> logger) : BackgroundService
    {
        private const int BatchSize = 20;
        private const int MaxAttempts = 10;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var processed = await ProcessBatchAsync(stoppingToken);

                    if (processed == 0)
                        await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "فشل تشغيل معالج إشعارات الـ Outbox.");
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                }
            }
        }

        private async Task<int> ProcessBatchAsync(CancellationToken stoppingToken)
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var delivery = scope.ServiceProvider.GetRequiredService<NotificationDeliveryService>();

            var now = SystemClock.UtcNow;
            var messages = await db.NotificationOutboxMessages
                .Where(message =>
                    message.ProcessedAtUtc == null &&
                    !message.IsDeadLettered &&
                    (message.NextAttemptAtUtc == null || message.NextAttemptAtUtc <= now))
                .OrderBy(message => message.Id)
                .Take(BatchSize)
                .ToListAsync(stoppingToken);

            if (messages.Count == 0)
                return 0;

            foreach (var stored in messages)
            {
                try
                {
                    var delivered = await delivery.DeliverAsync(
                        new NotificationMessage(stored.UserId, stored.Title, stored.Message),
                        stoppingToken);

                    if (delivered)
                    {
                        stored.ProcessedAtUtc = SystemClock.UtcNow;
                        stored.LastError = null;
                    }
                    else
                    {
                        MarkAttemptFailed(
                            stored,
                            "لم تؤكد القناة إرسال الإشعار.",
                            isPermanentFailure: false,
                            exception: null);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    MarkAttemptFailed(
                        stored,
                        ex.Message,
                        isPermanentFailure: false,
                        exception: ex);
                }

                await db.SaveChangesAsync(stoppingToken);
            }

            return messages.Count;
        }

        private void MarkAttemptFailed(
            NotificationOutboxMessage message,
            string error,
            bool isPermanentFailure,
            Exception? exception)
        {
            message.AttemptCount++;
            message.LastError = Truncate(error, 4000);
            message.ProcessedAtUtc = null;

            if (isPermanentFailure || message.AttemptCount >= MaxAttempts)
            {
                message.IsDeadLettered = true;
                logger.LogError(
                    exception,
                    "تم نقل الإشعار #{NotificationId} للمستخدم {UserId} إلى Dead Letter بعد {Attempts} محاولات. السبب: {Error}",
                    message.Id,
                    message.UserId,
                    message.AttemptCount,
                    message.LastError);
                return;
            }

            // 10s, 20s, 40s ... بحد أقصى 10 دقائق.
            var delaySeconds = Math.Min(600, Math.Pow(2, message.AttemptCount) * 5);
            message.NextAttemptAtUtc = SystemClock.UtcNow.AddSeconds(delaySeconds);

            logger.LogWarning(
                exception,
                "فشل إرسال الإشعار #{NotificationId} للمستخدم {UserId}، المحاولة {Attempts}. " +
                "المحاولة التالية بعد {DelaySeconds} ثانية.",
                message.Id,
                message.UserId,
                message.AttemptCount,
                delaySeconds);
        }

        private static string Truncate(string value, int maxLength)
            => value.Length <= maxLength ? value : value[..maxLength];
    }
}
