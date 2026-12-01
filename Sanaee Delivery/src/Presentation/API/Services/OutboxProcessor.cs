using Core.Domain.Time;
using Core.Application.Common.Models;
using Core.Domain.Common;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Outbox;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    /// <summary>
    /// يعالج أحداث المجال بعد نجاح المعاملة التي أنشأتها.
    /// كل حدث يُنشر مرة واحدة، وعند فشل أحد المعالجات يُعاد المحاولة
    /// بتأخير متزايد بدل إسقاط الحدث أو تعطيل الطلب الأصلي.
    /// </summary>
    public sealed class OutboxProcessor(
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxProcessor> logger) : BackgroundService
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
                    logger.LogError(ex, "فشل تشغيل معالج الـ Outbox.");
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                }
            }
        }

        private async Task<int> ProcessBatchAsync(CancellationToken stoppingToken)
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var now = SystemClock.UtcNow;
            var messages = await db.OutboxMessages
                .Where(message =>
                    message.ProcessedAtUtc == null &&
                    !message.IsDeadLettered &&
                    (message.NextAttemptAtUtc == null || message.NextAttemptAtUtc <= now))
                .OrderBy(message => message.Id)
                .Take(BatchSize)
                .ToListAsync(stoppingToken);

            if (messages.Count == 0)
                return 0;

            foreach (var message in messages)
            {
                try
                {
                    await PublishAsync(mediator, message, stoppingToken);
                    message.ProcessedAtUtc = SystemClock.UtcNow;
                    message.LastError = null;
                }
                catch (Exception ex)
                {
                    message.AttemptCount++;
                    message.LastError = Truncate(ex.ToString(), 4000);
                    message.ProcessedAtUtc = null;

                    if (message.AttemptCount >= MaxAttempts)
                    {
                        message.IsDeadLettered = true;
                        logger.LogError(
                            ex,
                            "تم إيقاف معالجة حدث Outbox #{OutboxId} بعد {Attempts} محاولات.",
                            message.Id,
                            message.AttemptCount);
                    }
                    else
                    {
                        // 10s, 20s, 40s ... بحد أقصى 10 دقائق.
                        var delaySeconds = Math.Min(600, Math.Pow(2, message.AttemptCount) * 5);
                        message.NextAttemptAtUtc = SystemClock.UtcNow.AddSeconds(delaySeconds);
                        logger.LogWarning(
                            ex,
                            "فشل معالجة حدث Outbox #{OutboxId}، المحاولة {Attempts}.",
                            message.Id,
                            message.AttemptCount);
                    }
                }

                await db.SaveChangesAsync(stoppingToken);
            }

            return messages.Count;
        }

        private static async Task PublishAsync(
            IMediator mediator,
            OutboxMessage message,
            CancellationToken cancellationToken)
        {
            var eventType = Type.GetType(message.EventType, throwOnError: false)
                ?? AppDomain.CurrentDomain.GetAssemblies()
                    .Select(assembly => assembly.GetType(message.EventType, throwOnError: false))
                    .FirstOrDefault(type => type is not null)
                ?? throw new InvalidOperationException(
                    $"تعذّر تحميل نوع الحدث المحفوظ: {message.EventType}");

            var domainEvent = System.Text.Json.JsonSerializer.Deserialize(
                message.Payload,
                eventType,
                OutboxSerialization.Options) as IDomainEvent
                ?? throw new InvalidOperationException(
                    $"تعذّر قراءة الحدث المحفوظ من النوع {eventType.FullName}.");

            var notificationType = typeof(DomainEventNotification<>).MakeGenericType(eventType);
            var notification = Activator.CreateInstance(notificationType, domainEvent)
                ?? throw new InvalidOperationException(
                    $"تعذّر إنشاء غلاف الإشعار للنوع {eventType.FullName}.");

            await mediator.Publish(notification, cancellationToken);
        }

        private static string Truncate(string value, int maxLength)
            => value.Length <= maxLength ? value : value[..maxLength];
    }
}
