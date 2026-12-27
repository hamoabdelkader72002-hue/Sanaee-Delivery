using Application.Common.Contracts;
using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Payments.Commands.ConfirmCashPayment
{
    public sealed class ConfirmCashPaymentCommandHandler(
        IUnitOfWork unitOfWork,
        OrderSettlementService settlementService,
        ICurrentUserService currentUser,
        IAuditContext? auditContext = null) : IRequestHandler<ConfirmCashPaymentCommand>
    {
        public async Task Handle(ConfirmCashPaymentCommand request, CancellationToken cts)
        {
            var payment =
                await unitOfWork.Repository<Payment>().GetByIdAsync(request.PaymentId, cts);

            if (payment is null)
                throw new NotFoundException(nameof(Payment), request.PaymentId);

            // تأكيد التحصيل النقدي متاح للعميل صاحب الدفعة أو مزوّد الطلب أو الأدمن
            var actorId = currentUser.GetRequiredUserId();
            var isCustomer = actorId == payment.UserId;

            if (!isCustomer && !currentUser.IsInRole(nameof(UserType.Admin)) && payment.OrderId is int orderId)
            {
                var order = await unitOfWork.Repository<Order>().GetByIdAsync(orderId, cts);
                if (order is null)
                    throw new NotFoundException(nameof(Order), orderId);

                var providerActor = await OrderActorResolver.ResolveProviderAsync(unitOfWork, order, cts);
                if (providerActor.ActorId != actorId)
                    throw new ForbiddenAccessException("تأكيد التحصيل النقدي متاح للعميل صاحب الدفعة أو مزوّد الطلب فقط.");
            }

            if (payment.Method != PaymentMethod.Cash || payment.Type != PaymentType.OrderPayment)
                throw new BadRequestException("هذه العملية ليست تحصيلاً نقدياً لطلب.");

            try
            {
                payment.ConfirmCashPayment(request.Code, SystemClock.UtcNow);
            }
            catch (DomainException)
            {
                // حفظ عدد المحاولات الفاشلة قبل إعادة الخطأ.
                await unitOfWork.CompleteAsync(cts);
                throw;
            }

            try
            {
                await unitOfWork.ExecuteInTransactionAsync(async ct =>
                {
                    await settlementService.SettleAsync(payment, ct);

                    var log = new AuditLog
                    {
                        EntityName = EntityName.Payment,
                        EntityId = payment.PaymentId,
                        Action = ActionType.CashCollected,
                        Reason = $"تأكيد العميل للتحصيل النقدي للطلب #{payment.OrderId}",
                        PerformedById = actorId,
                        IsSelfAction = isCustomer,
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

                if (current?.Status == PaymentStatus.Success)
                    return;

                throw new ConflictException(
                    "تعارضت عملية تأكيد التحصيل النقدي مع عملية أخرى. أعد تحميل الدفعة ثم حاول مجددًا.");
            }
        }
    }
}
