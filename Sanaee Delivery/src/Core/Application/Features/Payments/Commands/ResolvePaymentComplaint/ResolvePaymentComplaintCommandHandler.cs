using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using MediatR;

namespace Core.Application.Features.Payments.Commands.ResolvePaymentComplaint
{
    public sealed class ResolvePaymentComplaintCommandHandler(
        IUnitOfWork unitOfWork,
        IAuditContext? auditContext = null) : IRequestHandler<ResolvePaymentComplaintCommand>
    {
        public async Task Handle(ResolvePaymentComplaintCommand request, CancellationToken cts)
        {
            var complaint = await unitOfWork.Repository<PaymentComplaint>()
                .GetByIdAsync(request.ComplaintId, cts);

            if (complaint is null)
                throw new NotFoundException(nameof(PaymentComplaint), request.ComplaintId);

            if (complaint.Status == PaymentComplaintStatus.Resolved)
                return;

            _ = await unitOfWork.Repository<User>().GetByIdAsync(request.AdminId, cts)
                ?? throw new NotFoundException(nameof(User), request.AdminId);

            complaint.Resolve(request.AdminId, request.Note);

            await unitOfWork.Repository<AuditLog>().AddAsync(new AuditLog
            {
                EntityName = EntityName.PaymentComplaint,
                EntityId = complaint.ComplaintId,
                Action = ActionType.ComplaintResolved,
                Reason = $"إغلاق شكوى إدارية على الدفعة #{complaint.PaymentId}",
                PerformedById = request.AdminId,
                IsSelfAction = false,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext), cts);

            await unitOfWork.CompleteAsync(cts);
        }
    }
}