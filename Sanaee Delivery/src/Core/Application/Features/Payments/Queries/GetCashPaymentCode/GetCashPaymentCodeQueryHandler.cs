using Core.Domain.Time;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Payments.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Payments.Queries.GetCashPaymentCode
{
    public sealed class GetCashPaymentCodeQueryHandler(IUnitOfWork unitOfWork)
        : IRequestHandler<GetCashPaymentCodeQuery, CashPaymentCodeDto>
    {
        public async Task<CashPaymentCodeDto> Handle(GetCashPaymentCodeQuery request, CancellationToken cts)
        {
            var payment =
                await unitOfWork.Repository<Payment>().GetByIdAsync(request.PaymentId, cts);

            if (payment is null)
                throw new NotFoundException(nameof(Payment), request.PaymentId);

            if (payment.UserId != request.UserId)
                throw new ForbiddenAccessException("رمز التحقق متاح لصاحب الطلب فقط.");

            if (payment.Method != PaymentMethod.Cash || payment.Type != PaymentType.OrderPayment)
                throw new BadRequestException("هذه العملية ليست تحصيلاً نقدياً لطلب.");

            if (payment.Status != PaymentStatus.Pending)
                throw new BadRequestException("لا توجد عملية نقدية بانتظار التحصيل.");

            if (string.IsNullOrWhiteSpace(payment.CashOtpCode) || payment.CashOtpExpiresAt is null)
                throw new BadRequestException("لم يُصدر رمز تحقق لهذه العملية بعد.");

            if (SystemClock.UtcNow > payment.CashOtpExpiresAt.Value)
                throw new BadRequestException("انتهت صلاحية رمز التحقق. يرجى إعادة إصدار رمز جديد.");

            return new CashPaymentCodeDto
            {
                PaymentId = payment.PaymentId,
                Code = payment.CashOtpCode,
                ExpiresAt = payment.CashOtpExpiresAt.Value
            };
        }
    }
}
