using Core.Domain.Time;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Payments.Commands.ResolvePaymentDispute
{
    public sealed class ResolvePaymentDisputeCommandHandler(
        IUnitOfWork unitOfWork,
        OrderSettlementService settlementService) : IRequestHandler<ResolvePaymentDisputeCommand>
    {
        public async Task Handle(ResolvePaymentDisputeCommand request, CancellationToken cts)
        {
            var payment =
                await unitOfWork.Repository<Payment>().GetByIdAsync(request.PaymentId, cts);

            if (payment is null)
                throw new NotFoundException(nameof(Payment), request.PaymentId);

            var admin = await unitOfWork.Repository<User>().GetByIdAsync(request.AdminId, cts);

            if (admin is null)
                throw new NotFoundException(nameof(User), request.AdminId);

            var reference = request.Approve
                ? $"ADMIN-CASH-ORDER-{payment.OrderId}-P{payment.PaymentId}"
                : string.Empty;

            payment.ResolveDispute(request.Approve, request.Note, reference);

            if (request.Approve && payment.Type == PaymentType.OrderPayment)
                await settlementService.SettleAsync(payment, cts);

            await unitOfWork.Repository<AuditLog>().AddAsync(new AuditLog
            {
                EntityName = EntityName.Payment,
                EntityId = payment.PaymentId,
                Action = ActionType.DisputeResolved,
                Reason = request.Approve
                    ? $"اعتماد التحصيل النقدي للطلب #{payment.OrderId} بعد نزاع"
                    : $"رفض التحصيل النقدي للطلب #{payment.OrderId} بعد نزاع",
                PerformedById = request.AdminId,
                IsSelfAction = false,
                CreatedDate = SystemClock.UtcNow
            }, cts);

            await unitOfWork.CompleteAsync(cts);
        }
    }
}
