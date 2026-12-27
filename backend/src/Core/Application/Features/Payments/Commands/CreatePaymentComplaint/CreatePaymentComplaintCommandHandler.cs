using Application.Common.Contracts;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Payments.Commands.CreatePaymentComplaint
{
    public sealed class CreatePaymentComplaintCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditContext? auditContext = null) : IRequestHandler<CreatePaymentComplaintCommand, int>
    {
        public async Task<int> Handle(CreatePaymentComplaintCommand request, CancellationToken cts)
        {
            var payment = await unitOfWork.Repository<Payment>()
                .GetByIdAsync(request.PaymentId, cts);

            if (payment is null)
                throw new NotFoundException(nameof(Payment), request.PaymentId);

            if (payment.UserId != currentUser.GetRequiredUserId())
                throw new NotFoundException(nameof(Payment), request.PaymentId);

            if (payment.Method != PaymentMethod.Cash || payment.Type != PaymentType.OrderPayment)
                throw new BadRequestException(
                    "الشكوى الإدارية متاحة فقط لدفعات الطلبات النقدية.",
                    "COMPLAINT_CASH_ONLY");

            if (payment.Status != PaymentStatus.Success)
                throw new BadRequestException(
                    "الشكوى الإدارية متاحة فقط بعد نجاح التحصيل النقدي. قبل التأكيد استخدم مسار النزاع.",
                    "COMPLAINT_REQUIRES_SUCCESSFUL_CASH_PAYMENT");

            var hasOpenComplaint = await unitOfWork.Repository<PaymentComplaint>()
                .GetQueryable()
                .AnyAsync(c => c.PaymentId == payment.PaymentId &&
                               c.Status == PaymentComplaintStatus.Open, cts);

            if (hasOpenComplaint)
                throw new ConflictException("توجد شكوى مفتوحة بالفعل لهذه الدفعة.");

            var complaint = new PaymentComplaint(
                payment.PaymentId,
                request.UserId,
                request.Reason);

            await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                await unitOfWork.Repository<PaymentComplaint>().AddAsync(complaint, ct);
                await unitOfWork.CompleteAsync(ct);

                await unitOfWork.Repository<AuditLog>().AddAsync(new AuditLog
                {
                    EntityName = EntityName.PaymentComplaint,
                    EntityId = complaint.ComplaintId,
                    Action = ActionType.ComplaintOpened,
                    Reason = $"شكوى إدارية على الدفعة #{payment.PaymentId}: {complaint.Reason}",
                    PerformedById = request.UserId,
                    IsSelfAction = true,
                    CreatedDate = SystemClock.UtcNow
                }.WithRequestContext(auditContext), ct);

                await unitOfWork.CompleteAsync(ct);
            }, cts);

            return complaint.ComplaintId;
        }
    }
}