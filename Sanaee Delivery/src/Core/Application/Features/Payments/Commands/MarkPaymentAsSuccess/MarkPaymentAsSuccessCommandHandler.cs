using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Payments.Commands.MarkPaymentAsSuccess
{
    public sealed class MarkPaymentAsSuccessCommandHandler(
        IUnitOfWork unitOfWork,
        OrderSettlementService settlementService,
        IAuditContext? auditContext = null) : IRequestHandler<MarkPaymentAsSuccessCommand>
    {
        public async Task Handle(MarkPaymentAsSuccessCommand request, CancellationToken cts)
        {
            var payment =
                await unitOfWork.Repository<Payment>().GetByIdAsync(request.PaymentId, cts);

            if (payment is null)
                throw new NotFoundException(nameof(Payment), request.PaymentId);

            // تأكيد ناجح سابقًا لا يُنفّذ أي إضافة جديدة للرصيد أو تسوية مرة ثانية.
            if (payment.Status == PaymentStatus.Success)
                return;

            // الدفعة الفاشلة لا تُعاد للحياة يدويًا؛ يجب إنشاء دفعة جديدة بمرجع جديد.
            // الاستثناء الوحيد: نجاح متأخر موثّق من Webhook بعد أن عُلّمت الدفعة فاشلة.
            if (payment.Status == PaymentStatus.Failed && !request.AllowFailedRecovery)
                throw new BadRequestException("لا يمكن تأكيد دفعة فاشلة. أنشئ دفعة جديدة.");

            if (payment.Method == PaymentMethod.Wallet)
            {
                throw new BadRequestException(
                    "دفعة المحفظة تُخصم وتُعتمد تلقائيًا عند إنشائها، ولا يمكن تأكيدها يدويًا.");
            }

            if (payment.Type == PaymentType.WalletTopUp &&
                payment.Method is PaymentMethod.Cash or PaymentMethod.Wallet)
            {
                throw new BadRequestException(
                    "شحن المحفظة يتطلب وسيلة دفع خارجية، ولا يمكن تأكيده نقدًا أو من المحفظة.");
            }

            try
            {
                await unitOfWork.ExecuteInTransactionAsync(async ct =>
                {
                    if (payment.Status == PaymentStatus.Disputed)
                    {
                        payment.ResolveDispute(
                            approve: true,
                            note: "تم اعتماد التحصيل من لوحة التحكم",
                            transactionReference: request.TransactionReference);
                    }
                    else
                    {
                        payment.MarkAsSuccess(request.TransactionReference);
                    }

                    // شحن المحفظة يُضاف فقط بعد تأكيد الدفع، وليس عند إنشاء الدفعة.
                    if (payment.Type == PaymentType.WalletTopUp)
                        await CreditWalletTopUpAsync(payment, ct);

                    if (payment.Type == PaymentType.OrderPayment)
                        await settlementService.SettleAsync(payment, ct);

                    var actorId = request.AdminId is > 0 ? request.AdminId : auditContext?.ActorId;

                    if (actorId is null)
                    {
                        actorId = request.IsSystemAction
                            ? payment.UserId
                            : await AuditActorResolver.FindFirstAdminIdAsync(unitOfWork, ct) ?? payment.UserId;
                    }

                    await AddConfirmationAuditLogAsync(payment, actorId.Value, isSelfAction: false, ct);

                    await unitOfWork.CompleteAsync(ct);
                }, cts);
            }
            catch (DbUpdateConcurrencyException)
            {
                // إذا نجح طلب آخر في نفس اللحظة، نعتبر هذه المحاولة مكررة وننهيها بهدوء.
                var current = await unitOfWork.Repository<Payment>()
                    .GetQueryable()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PaymentId == request.PaymentId, cts);

                if (current?.Status == PaymentStatus.Success)
                    return;

                throw new ConflictException(
                    "تعارضت عملية تأكيد الدفع مع عملية أخرى. أعد تحميل الدفعة ثم حاول مجددًا.");
            }
        }

        private async Task CreditWalletTopUpAsync(Payment payment, CancellationToken cts)
        {
            var wallet = await unitOfWork.Repository<Wallet>()
                .GetQueryable()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(w => w.UserId == payment.UserId, cts)
                ?? throw new NotFoundException("لم يتم العثور على محفظة لهذا المستخدم.");

            try
            {
                wallet.CreditTopUp(payment.Amount);
            }
            catch (InvalidOperationException ex)
            {
                throw new BadRequestException($"تعذّر شحن المحفظة: {ex.Message}");
            }

            await unitOfWork.Repository<WalletTransaction>().AddAsync(
                new WalletTransaction(
                    payment.Amount,
                    TransactionType.Deposit,
                    $"شحن رصيد المحفظة — دفعة #{payment.PaymentId}",
                    wallet.WalletId),
                cts);
        }

        private async Task AddConfirmationAuditLogAsync(
            Payment payment,
            int performedById,
            bool isSelfAction,
            CancellationToken cts)
        {
            var log = new AuditLog
            {
                EntityName = EntityName.Payment,
                EntityId = payment.PaymentId,
                Action = ActionType.PaymentConfirmed,
                Reason = payment.Type == PaymentType.WalletTopUp
                    ? $"تأكيد شحن محفظة بمبلغ {payment.Amount:0.00} — مرجع {payment.TransactionReference}"
                    : $"تأكيد دفع {payment.Method} بمبلغ {payment.Amount:0.00} — مرجع {payment.TransactionReference}",
                PerformedById = performedById,
                IsSelfAction = isSelfAction,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);
        }
    }
}
