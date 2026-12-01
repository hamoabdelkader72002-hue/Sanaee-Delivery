using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Payments;
using Core.Domain.Common;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Common.Services
{
    /// <summary>
    /// يعالج مدفوعات الطلب عند إلغائه:
    /// - الدفعات الناجحة تُسترد (مع عكس تسوية المزوّد وإعادة المبلغ لمحفظة العميل إن دفع بالمحفظة).
    /// - الدفعات المعلّقة تُغلق كفاشلة.
    /// - النزاعات المفتوحة تُغلق لصالح عدم التحصيل.
    /// </summary>
    public class OrderRefundService(
        IUnitOfWork unitOfWork,
        OrderSettlementService settlementService,
        IExternalPaymentGateway externalPaymentGateway,
        IAuditContext? auditContext = null)
    {
        private const int MaxReasonLength = 500;

        public async Task<int> RefundOrderPaymentsAsync(
            Order order,
            int performedByUserId,
            bool isSelfAction,
            string? reason,
            CancellationToken cts,
            bool refundSuccessfulPayments = true)
        {
            var payments = await unitOfWork.Repository<Payment>().GetQueryable()
                .Where(p => p.OrderId == order.Id && p.Type == PaymentType.OrderPayment)
                .ToListAsync(cts);

            var refundedCount = 0;
            var normalizedReason = NormalizeReason(reason);

            foreach (var payment in payments)
            {
                switch (payment.Status)
                {
                    case PaymentStatus.Success when refundSuccessfulPayments:
                        await RefundSuccessfulPaymentAsync(
                            payment,
                            normalizedReason,
                            cts,
                            allowNegativeProviderBalance:
                                PlatformPolicy.AllowNegativeProviderBalanceOnRefund);

                        await AddRefundAuditLogAsync(
                            payment,
                            performedByUserId,
                            isSelfAction,
                            normalizedReason,
                            cts);

                        refundedCount++;
                        break;

                    case PaymentStatus.Pending:
                        await CancelExternalPaymentIfNeededAsync(payment, cts);
                        payment.MarkAsFailed();
                        await AddPaymentFailureAuditLogAsync(
                            payment,
                            performedByUserId,
                            isSelfAction,
                            normalizedReason,
                            cts);
                        break;

                    case PaymentStatus.Disputed:
                        var disputeNote = $"أُغلق النزاع بسبب إلغاء الطلب: {normalizedReason}";
                        if (disputeNote.Length > MaxReasonLength)
                            disputeNote = disputeNote[..MaxReasonLength];

                        payment.ResolveDispute(
                            approve: false,
                            note: disputeNote,
                            transactionReference: string.Empty);

                        await AddPaymentFailureAuditLogAsync(
                            payment,
                            performedByUserId,
                            isSelfAction,
                            disputeNote,
                            cts);
                        break;
                }
            }

            return refundedCount;
        }

        /// <summary>
        /// يسترد دفعة ناجحة واحدة. تُستخدم أيضًا في الاسترداد اليدوي من لوحة الإدارة.
        /// </summary>
        public async Task RefundSuccessfulPaymentAsync(
            Payment payment,
            string? reason,
            CancellationToken cts,
            bool? allowNegativeProviderBalance = null,
            bool externalRefundAlreadyCompleted = false,
            string? externalRefundId = null)
        {
            var allowNegativeBalance = allowNegativeProviderBalance
                                       ?? PlatformPolicy.AllowNegativeProviderBalanceOnRefund;
            if (payment.Type != PaymentType.OrderPayment)
                throw new BadRequestException("لا يمكن استرداد هذا النوع من المدفوعات من هذه الشاشة.");

            if (payment.Status != PaymentStatus.Success)
                throw new DomainException("لا يمكن استرداد دفعة غير ناجحة.");

            // الدفع النقدي يُسوّى كعهدة على الفني، ولا يُسترد مالياً بعد تأكيد التحصيل.
            if (payment.Method == PaymentMethod.Cash)
                throw new BadRequestException(
                    "لا يمكن استرداد دفعة نقدية بعد تأكيد التحصيل. الاسترداد المالي متاح فقط قبل التأكيد.",
                    "CASH_REFUND_NOT_ALLOWED_AFTER_SETTLEMENT");

            // البطاقة والمحفظة لهما مسار refund آلي. فوري/فودافون كاش/النقد
            // يتطلبان تأكيدًا يدويًا ومرجعًا حتى لا تُعلَّم الدفعة مستردة دون رد المال فعليًا.
            var requiresManualConfirmation =
                payment.Method is not (PaymentMethod.CreditCard or PaymentMethod.Wallet);

            if (requiresManualConfirmation && !externalRefundAlreadyCompleted)
                throw new BadRequestException(
                    "هذه الوسيلة تتطلب تأكيد الاسترداد اليدوي ومرجع العملية. استرد المبلغ من مزوّد الدفع ثم أعد المحاولة مع externalRefundAlreadyCompleted=true.",
                    "REFUND_REQUIRES_MANUAL_CONFIRMATION");

            if (requiresManualConfirmation && string.IsNullOrWhiteSpace(externalRefundId))
                throw new BadRequestException(
                    "مرجع الاسترداد اليدوي (externalRefundId) مطلوب لتوثيق العملية.",
                    "REFUND_REFERENCE_REQUIRED");

            // نعكس التسوية أولًا حتى لا يحدث استرداد خارجي ثم تفشل التسوية الداخلية.
            await settlementService.ReverseSettlementAsync(
                payment,
                cts,
                allowNegativeBalance);

            // البطاقة تُسترد عند Stripe بعد نجاح عكس التسوية.
            if (payment.Method == PaymentMethod.CreditCard &&
                !externalRefundAlreadyCompleted)
            {
                if (string.IsNullOrWhiteSpace(payment.ExternalPaymentId))
                    throw new BadRequestException(
                        "هذه الدفعة لا تحمل مرجع Stripe، لذلك لا يمكن استردادها تلقائيًا. استردها من لوحة Stripe ثم أعد المحاولة مع externalRefundAlreadyCompleted=true.",
                        "REFUND_REQUIRES_MANUAL_CONFIRMATION");

                try
                {
                    var externalRefund = await externalPaymentGateway.RefundAsync(
                        payment.ExternalPaymentId,
                        payment.Amount,
                        cts);

                    externalRefundId = externalRefund.RefundId;
                }
                catch (Exception ex)
                {
                    throw new ExternalServiceException(
                        "تعذّر تنفيذ الاسترداد لدى بوابة الدفع. لم يتم تغيير حالة الدفعة.",
                        ex);
                }
            }

            if (payment.Method == PaymentMethod.Wallet)
                await CreditCustomerWalletAsync(payment, cts);

            payment.Refund(externalRefundId);
        }

        private async Task CancelExternalPaymentIfNeededAsync(
            Payment payment,
            CancellationToken cts)
        {
            if (payment.Method != PaymentMethod.CreditCard ||
                string.IsNullOrWhiteSpace(payment.ExternalPaymentId))
                return;

            try
            {
                await externalPaymentGateway.CancelPaymentIntentAsync(
                    payment.ExternalPaymentId,
                    cts);
            }
            catch (Exception ex)
            {
                // لا نعلّم الدفعة فاشلة إذا تعذّر إلغاء PaymentIntent؛
                // قد يكون قد نجح بالفعل، وإغلاقه داخليًا قد يسبب شحنًا صامتًا.
                throw new ExternalServiceException(
                    "تعذّر إلغاء عملية الدفع لدى بوابة الدفع. لم يتم إلغاء الطلب/تعليم الدفعة كفاشلة.",
                    ex);
            }
        }

        private async Task CreditCustomerWalletAsync(Payment payment, CancellationToken cts)
        {
            var wallet = await unitOfWork.Repository<Wallet>().GetQueryable()
                             .IgnoreQueryFilters()
                             .FirstOrDefaultAsync(w => w.UserId == payment.UserId, cts)
                         ?? throw new DomainException("لا توجد محفظة للعميل لاسترداد المبلغ إليها.");

            // استخدام CreditRefund حتى لو كانت المحفظة مجمّدة: حق العميل في الاسترداد لا يسقط بالتجميد.
            wallet.CreditRefund(payment.Amount);

            await unitOfWork.Repository<WalletTransaction>().AddAsync(
                new WalletTransaction(
                    payment.Amount,
                    TransactionType.Refund,
                    $"استرداد قيمة الطلب #{payment.OrderId} بعد إلغائه",
                    wallet.WalletId,
                    payment.OrderId),
                cts);
        }

        private async Task AddRefundAuditLogAsync(
            Payment payment,
            int performedByUserId,
            bool isSelfAction,
            string reason,
            CancellationToken cts)
        {
            var log = new AuditLog
            {
                EntityName = EntityName.Payment,
                EntityId = payment.PaymentId,
                Action = ActionType.PaymentRefunded,
                Reason = reason,
                PerformedById = performedByUserId,
                IsSelfAction = isSelfAction,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);
        }

        private async Task AddPaymentFailureAuditLogAsync(
            Payment payment,
            int performedByUserId,
            bool isSelfAction,
            string reason,
            CancellationToken cts)
        {
            var log = new AuditLog
            {
                EntityName = EntityName.Payment,
                EntityId = payment.PaymentId,
                Action = ActionType.PaymentFailed,
                Reason = reason,
                PerformedById = performedByUserId,
                IsSelfAction = isSelfAction,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);
        }

        private static string NormalizeReason(string? reason)
        {
            var text = string.IsNullOrWhiteSpace(reason)
                ? "استرداد تلقائي بسبب إلغاء الطلب"
                : reason.Trim();

            return text.Length <= MaxReasonLength
                ? text
                : text[..MaxReasonLength];
        }
    }
}
