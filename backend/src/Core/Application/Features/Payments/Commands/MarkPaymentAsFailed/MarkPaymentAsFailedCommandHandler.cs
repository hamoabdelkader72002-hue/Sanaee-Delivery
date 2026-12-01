using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Payments;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Payments.Commands.MarkPaymentAsFailed
{
    public sealed class MarkPaymentAsFailedCommandHandler(
        IUnitOfWork unitOfWork,
        IExternalPaymentGateway externalPaymentGateway,
        IAuditContext? auditContext = null) : IRequestHandler<MarkPaymentAsFailedCommand>
    {
        public async Task Handle(MarkPaymentAsFailedCommand request, CancellationToken cts)
        {
            var payment =
                await unitOfWork.Repository<Payment>().GetByIdAsync(request.PaymentId, cts);

            if (payment is null)
                throw new NotFoundException(nameof(Payment), request.PaymentId);

            if (payment.Status == PaymentStatus.Failed)
                return;

            // لا نغلق دفعة بطاقة داخليًا قبل إلغاء PaymentIntent لدى Stripe،
            // وإلا فقد يدفعها العميل لاحقًا بينما النظام يعتبرها فاشلة.
            if (payment.Status == PaymentStatus.Pending &&
                !request.ExternalCancellationConfirmed &&
                payment.Method == PaymentMethod.CreditCard &&
                !string.IsNullOrWhiteSpace(payment.ExternalPaymentId))
            {
                try
                {
                    await externalPaymentGateway.CancelPaymentIntentAsync(
                        payment.ExternalPaymentId,
                        cts);
                }
                catch (Exception ex)
                {
                    throw new ExternalServiceException(
                        "تعذّر إلغاء عملية الدفع لدى بوابة الدفع. لم يتم تعليم الدفعة كفاشلة.",
                        ex);
                }
            }

            try
            {
                if (payment.Status == PaymentStatus.Disputed)
                {
                    payment.ResolveDispute(
                        approve: false,
                        note: "تم رفض التحصيل من لوحة التحكم",
                        transactionReference: string.Empty);
                }
                else
                {
                    payment.MarkAsFailed();
                }

                var actorId = request.AdminId is > 0 ? request.AdminId : auditContext?.ActorId;

                if (actorId is null)
                {
                    actorId = request.IsSystemAction
                        ? payment.UserId
                        : await AuditActorResolver.FindFirstAdminIdAsync(unitOfWork, cts) ?? payment.UserId;
                }

                var log = new AuditLog
                {
                    EntityName = EntityName.Payment,
                    EntityId = payment.PaymentId,
                    Action = ActionType.PaymentFailed,
                    Reason = payment.OrderId is null
                        ? $"تعليم الدفعة #{payment.PaymentId} كفاشلة"
                        : $"تعليم دفعة الطلب #{payment.OrderId} كفاشلة",
                    PerformedById = actorId.Value,
                    IsSelfAction = false,
                    CreatedDate = SystemClock.UtcNow
                }.WithRequestContext(auditContext);

                await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);

                await unitOfWork.CompleteAsync(cts);
            }
            catch (DbUpdateConcurrencyException)
            {
                var current = await unitOfWork.Repository<Payment>()
                    .GetQueryable()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PaymentId == request.PaymentId, cts);

                if (current?.Status == PaymentStatus.Failed)
                    return;

                throw new ConflictException(
                    "تعارضت عملية تعليم الدفع كفاشل مع عملية أخرى. أعد تحميل الدفعة ثم حاول مجددًا.");
            }
        }
    }
}
