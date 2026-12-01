using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Payments;
using Core.Application.Common.Services;
using Core.Application.Features.Payments.Commands.MarkPaymentAsFailed;
using Core.Application.Features.Payments.Commands.MarkPaymentAsSuccess;
using Core.Domain.Common;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Payments.Commands.HandleExternalPaymentWebhook
{
    /// <summary>
    /// يعالج الأحداث القادمة من Stripe بعد التحقق من توقيعها.
    /// Stripe مصدر الحقيقة للدفع الخارجي، وليس استدعاء العميل.
    /// </summary>
    public sealed class HandleExternalPaymentWebhookCommandHandler(
        IUnitOfWork unitOfWork,
        ISender sender,
        OrderRefundService refundService,
        IAuditContext? auditContext = null)
        : IRequestHandler<HandleExternalPaymentWebhookCommand>
    {
        public async Task Handle(
            HandleExternalPaymentWebhookCommand request,
            CancellationToken cts)
        {
            var webhookEvent = request.Event;

            if (webhookEvent.Type == ExternalPaymentWebhookEventType.Ignored)
                return;

            var payment = await FindPaymentAsync(webhookEvent, cts);

            // حدث لا يخص دفعة عندنا: نرجعه بنجاح حتى لا يعيد Stripe إرساله بلا نهاية.
            if (payment is null || payment.Method != PaymentMethod.CreditCard)
                return;

            switch (webhookEvent.Type)
            {
                case ExternalPaymentWebhookEventType.PaymentSucceeded:
                    await HandleSucceededAsync(payment, webhookEvent, cts);
                    break;

                case ExternalPaymentWebhookEventType.PaymentFailed:
                    await HandleFailedAsync(payment, cts);
                    break;

                case ExternalPaymentWebhookEventType.PaymentRefunded:
                    await HandleRefundedAsync(payment, webhookEvent, cts);
                    break;
            }
        }

        private async Task HandleSucceededAsync(
            Payment payment,
            ExternalPaymentWebhookEvent webhookEvent,
            CancellationToken cts)
        {
            // التكرار أو حدث متأخر بعد الاسترداد لا يجب أن يضيف رصيدًا أو يسوي مرة ثانية.
            if (payment.Status is PaymentStatus.Success or PaymentStatus.Refunded)
                return;

            var wasFailed = payment.Status == PaymentStatus.Failed;

            if (payment.Status is not (PaymentStatus.Pending or PaymentStatus.Failed))
                return;

            if (webhookEvent.Amount is decimal amount && amount != payment.Amount)
                return;

            if (string.IsNullOrWhiteSpace(webhookEvent.PaymentIntentId))
                return;

            if (string.IsNullOrWhiteSpace(payment.ExternalPaymentId))
            {
                if (wasFailed)
                    return;

                payment.AttachExternalPayment(webhookEvent.PaymentIntentId);
                await unitOfWork.CompleteAsync(cts);
            }

            await sender.Send(
                new MarkPaymentAsSuccessCommand(
                    payment.PaymentId,
                    webhookEvent.PaymentIntentId,
                    IsSystemAction: true,
                    AllowFailedRecovery: wasFailed),
                cts);

            // نجاح متأخر لدفعة كانت Failed: إذا كان الطلب قد أُلغي، نرد المبلغ فورًا
            // بدل ترك العميل مدفوعًا مقابل طلب ملغى.
            if (wasFailed &&
                payment.Type == PaymentType.OrderPayment &&
                payment.OrderId is int orderId)
            {
                var order = await unitOfWork.Repository<Order>().GetByIdAsync(orderId, cts);

                if (order?.Status == OrderStatus.Cancelled)
                {
                    var refreshed = await unitOfWork.Repository<Payment>()
                        .GetByIdAsync(payment.PaymentId, cts);

                    if (refreshed is not null)
                    {
                        await refundService.RefundSuccessfulPaymentAsync(
                            refreshed,
                            "استرداد تلقائي لنجاح متأخر بعد إلغاء الطلب",
                            cts);

                        await unitOfWork.CompleteAsync(cts);
                    }
                }
            }
        }

        private async Task HandleFailedAsync(Payment payment, CancellationToken cts)
        {
            if (payment.Status != PaymentStatus.Pending)
                return;

            await sender.Send(
                new MarkPaymentAsFailedCommand(
                    payment.PaymentId,
                    IsSystemAction: true,
                    ExternalCancellationConfirmed: true),
                cts);
        }

        private async Task HandleRefundedAsync(
            Payment payment,
            ExternalPaymentWebhookEvent webhookEvent,
            CancellationToken cts)
        {
            if (payment.Status != PaymentStatus.Success)
                return;

            // لا ندعم حاليًا إلا الاسترداد الكامل، لأن عكس التسوية الجزئية
            // يحتاج توزيعًا مختلفًا لأرباح المزوّد وعمولة المنصة.
            if (webhookEvent.Amount is decimal amount && amount != payment.Amount)
                return;

            try
            {
                await unitOfWork.ExecuteInTransactionAsync(async ct =>
                {
                    if (payment.Type == PaymentType.OrderPayment)
                    {
                        await refundService.RefundSuccessfulPaymentAsync(
                            payment,
                            reason: "استرداد خارجي من Stripe",
                            ct,
                            allowNegativeProviderBalance:
                                PlatformPolicy.AllowNegativeProviderBalanceOnRefund,
                            externalRefundAlreadyCompleted: true,
                            externalRefundId: webhookEvent.ExternalRefundId);
                    }
                    else if (payment.Type == PaymentType.WalletTopUp)
                    {
                        await RefundWalletTopUpAsync(payment, webhookEvent.ExternalRefundId, ct);
                    }
                    else
                    {
                        payment.Refund(webhookEvent.ExternalRefundId);
                    }

                    await AddRefundAuditLogAsync(payment, webhookEvent, ct);
                    await unitOfWork.CompleteAsync(ct);
                }, cts);
            }
            catch (DbUpdateConcurrencyException)
            {
                var current = await unitOfWork.Repository<Payment>()
                    .GetQueryable()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PaymentId == payment.PaymentId, cts);

                if (current?.Status == PaymentStatus.Refunded)
                    return;

                throw new ConflictException(
                    "تعارض استرداد Stripe مع عملية أخرى على نفس الدفعة. أعد المحاولة.");
            }
        }

        private async Task RefundWalletTopUpAsync(
            Payment payment,
            string? externalRefundId,
            CancellationToken cts)
        {
            var wallet = await unitOfWork.Repository<Wallet>()
                .GetQueryable()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(w => w.UserId == payment.UserId, cts)
                ?? throw new DomainException(
                    "لا توجد محفظة للعميل لخصم شحن المحفظة بعد استرداده.");

            // WithdrawForPlatform يسمح بالخصم حتى لو كانت المحفظة مجمّدة أو أصبح الرصيد سالبًا،
            // لأن الاسترداد/الـ chargeback يعني أن المبلغ لم يعد ملكًا للعميل.
            wallet.WithdrawForPlatform(payment.Amount);

            await unitOfWork.Repository<WalletTransaction>().AddAsync(
                new WalletTransaction(
                    payment.Amount,
                    TransactionType.TopUpReversal,
                    $"عكس شحن المحفظة بعد استرداد خارجي — دفعة #{payment.PaymentId}",
                    wallet.WalletId),
                cts);

            payment.Refund(externalRefundId);
        }

        private async Task<Payment?> FindPaymentAsync(
            ExternalPaymentWebhookEvent webhookEvent,
            CancellationToken cts)
        {
            if (!string.IsNullOrWhiteSpace(webhookEvent.PaymentIntentId))
            {
                var byExternalId = await unitOfWork.Repository<Payment>()
                    .GetQueryable()
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(
                        p => p.ExternalPaymentId == webhookEvent.PaymentIntentId,
                        cts);

                if (byExternalId is not null)
                    return byExternalId;
            }

            if (webhookEvent.PaymentId is not int paymentId)
                return null;

            var byPaymentId = await unitOfWork.Repository<Payment>()
                .GetByIdAsync(paymentId, cts);

            if (byPaymentId is null)
                return null;

            if (string.IsNullOrWhiteSpace(byPaymentId.ExternalPaymentId) &&
                !string.IsNullOrWhiteSpace(webhookEvent.PaymentIntentId))
            {
                byPaymentId.AttachExternalPayment(webhookEvent.PaymentIntentId);
                await unitOfWork.CompleteAsync(cts);
                return byPaymentId;
            }

            if (!string.IsNullOrWhiteSpace(byPaymentId.ExternalPaymentId) &&
                !string.Equals(
                    byPaymentId.ExternalPaymentId,
                    webhookEvent.PaymentIntentId,
                    StringComparison.Ordinal))
                return null;

            return byPaymentId;
        }

        private async Task AddRefundAuditLogAsync(
            Payment payment,
            ExternalPaymentWebhookEvent webhookEvent,
            CancellationToken cts)
        {
            var reference = webhookEvent.ExternalRefundId ??
                            webhookEvent.PaymentIntentId ??
                            "—";

            var log = new AuditLog
            {
                EntityName = EntityName.Payment,
                EntityId = payment.PaymentId,
                Action = ActionType.PaymentRefunded,
                Reason = $"استرداد خارجي من Stripe — مرجع {reference}",
                PerformedById = payment.UserId,
                IsSelfAction = false,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);
        }
    }
}
