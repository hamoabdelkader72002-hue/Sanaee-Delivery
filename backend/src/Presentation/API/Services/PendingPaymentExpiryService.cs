using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.Payments.Commands.MarkPaymentAsFailed;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    /// <summary>
    /// يغلق دفعات البطاقة المعلّقة القديمة ويلغي PaymentIntent لدى Stripe،
    /// حتى لا تبقى الدفعة المعلّقة تحجب إنشاء دفعة جديدة إلى الأبد.
    /// </summary>
    public sealed class PendingPaymentExpiryService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<PendingPaymentExpiryService> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var enabled = !bool.TryParse(
                configuration["Payments:ExpirePendingPayments"],
                out var configured) || configured;

            if (!enabled)
                return;

            var sweepMinutes = ReadPositiveInt(
                configuration["Payments:PendingExpirySweepMinutes"],
                fallback: 5);

            var lifetimeMinutes = ReadPositiveInt(
                configuration["Payments:PendingLifetimeMinutes"],
                fallback: 30);

            // تأخير أولي يمنع التداخل مع اختبارات التشغيل القصيرة.
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(sweepMinutes));

            do
            {
                try
                {
                    await ExpireAsync(lifetimeMinutes, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "تعذّر تنفيذ دورة إغلاق دفعات البطاقة المعلّقة.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        private async Task ExpireAsync(int lifetimeMinutes, CancellationToken cts)
        {
            using var scope = scopeFactory.CreateScope();

            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            var cutoff = DateTime.UtcNow.AddMinutes(-lifetimeMinutes);

            var paymentIds = await unitOfWork.Repository<Payment>()
                .GetQueryable()
                .Where(p => p.Status == PaymentStatus.Pending &&
                            p.Method == PaymentMethod.CreditCard &&
                            p.ExternalPaymentId != null &&
                            p.CreatedAt < cutoff)
                .OrderBy(p => p.CreatedAt)
                .Select(p => p.PaymentId)
                .Take(50)
                .ToListAsync(cts);

            foreach (var paymentId in paymentIds)
            {
                try
                {
                    // سيقوم المعالج بإلغاء PaymentIntent ثم تعليم الدفعة فاشلة.
                    await sender.Send(
                        new MarkPaymentAsFailedCommand(paymentId, IsSystemAction: true),
                        cts);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(
                        ex,
                        "تعذّر إغلاق الدفعة المعلّقة {PaymentId}. ستُعاد المحاولة في الدورة التالية.",
                        paymentId);
                }
            }
        }

        private static int ReadPositiveInt(string? value, int fallback)
            => int.TryParse(value, out var parsed) && parsed > 0 ? parsed : fallback;
    }
}
