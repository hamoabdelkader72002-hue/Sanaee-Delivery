using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using MediatR;

namespace Core.Application.Features.Payments.Commands.DisputePayment
{
    public sealed class DisputePaymentCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<DisputePaymentCommand>
    {
        public async Task Handle(DisputePaymentCommand request, CancellationToken cts)
        {
            var payment =
                await unitOfWork.Repository<Payment>().GetByIdAsync(request.PaymentId, cts);

            if (payment is null)
                throw new NotFoundException(nameof(Payment), request.PaymentId);

            if (payment.UserId != request.UserId)
                throw new ForbiddenAccessException("لا يمكن الاعتراض على دفعة لا تخص هذا العميل.");

            payment.Dispute(request.Reason);

            await unitOfWork.CompleteAsync(cts);
        }
    }
}
