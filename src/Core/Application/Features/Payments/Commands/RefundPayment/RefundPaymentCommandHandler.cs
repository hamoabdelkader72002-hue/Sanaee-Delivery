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

namespace Core.Application.Features.Payments.Commands.RefundPayment
{
    public sealed class RefundPaymentCommandHandler(
        IUnitOfWork unitOfWork,
        OrderRefundService refundService,
        IAuditContext? auditContext = null) : IRequestHandler<RefundPaymentCommand>
    {
        public async Task Handle(RefundPaymentCommand request, CancellationToken cts)
        {
            var payment =
                await unitOfWork.Repository<Payment>().GetByIdAsync(request.PaymentId, cts);

            if (payment is null)
                throw new NotFoundException(nameof(Payment), request.PaymentId);

            if (payment.Type != PaymentType.OrderPayment)
                throw new BadRequestException("لا يمكن استرداد دفعة غير مرتبطة بدفع طلب.");

            // لا يُسمح باسترداد الدفع النقدي بعد تأكيد التحصيل؛ يُعالج كشكوى إدارية.
            if (payment.Method == PaymentMethod.Cash)
                throw new BadRequestException(
                    "لا يمكن استرداد دفعة نقدية بعد تأكيد التحصيل. الاسترداد المالي متاح فقط قبل التأكيد.",
                    "CASH_REFUND_NOT_ALLOWED_AFTER_SETTLEMENT");

            // الاسترداد متكرر بأمان: لو تم بالفعل لا نعيد استدعاء Stripe.
            if (payment.Status == PaymentStatus.Refunded)
                return;

            try
            {
                await unitOfWork.ExecuteInTransactionAsync(async ct =>
                {
                    await refundService.RefundSuccessfulPaymentAsync(
                        payment,
                        $"استرداد يدوي للطلب #{payment.OrderId}",
                        ct,
                        externalRefundAlreadyCompleted: request.ExternalRefundAlreadyCompleted,
                        externalRefundId: request.ExternalRefundId);

                    var actorId = request.AdminId is > 0 ? request.AdminId : auditContext?.ActorId;
                    actorId ??= await AuditActorResolver.FindFirstAdminIdAsync(unitOfWork, ct);
                    actorId ??= payment.UserId;

                    var log = new AuditLog
                    {
                        EntityName = EntityName.Payment,
                        EntityId = payment.PaymentId,
                        Action = ActionType.PaymentRefunded,
                        Reason = $"استرداد يدوي للطلب #{payment.OrderId}",
                        PerformedById = actorId.Value,
                        IsSelfAction = false,
                        CreatedDate = SystemClock.UtcNow
                    }.WithRequestContext(auditContext);

                    await unitOfWork.Repository<AuditLog>().AddAsync(log, ct);
                    await unitOfWork.CompleteAsync(ct);
                }, cts);
            }
            catch (DbUpdateConcurrencyException)
            {
                var current = await unitOfWork.Repository<Payment>()
                    .GetQueryable()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PaymentId == request.PaymentId, cts);

                if (current?.Status == PaymentStatus.Refunded)
                    return;

                throw new ConflictException(
                    "تعارضت عملية الاسترداد مع عملية أخرى على نفس الدفعة. أعد المحاولة.");
            }
        }
    }
}
