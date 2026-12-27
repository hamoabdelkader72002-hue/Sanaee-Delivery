using Core.Domain.Time;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Utilities;
using Core.Application.Features.Payments.Commands.CreatePayment;
using Core.Application.Features.Payments.Dtos;
using Core.Domain.Common;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Application.Common.Contracts;

namespace Core.Application.Features.Payments.Commands.ReissueCashPaymentCode
{
    public sealed class ReissueCashPaymentCodeCommandHandler(
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        ICurrentUserService currentUser)
        : IRequestHandler<ReissueCashPaymentCodeCommand, CashPaymentCodeDto>
    {
        public async Task<CashPaymentCodeDto> Handle(ReissueCashPaymentCodeCommand request, CancellationToken cts)
        {
            var payment =
                await unitOfWork.Repository<Payment>().GetByIdAsync(request.PaymentId, cts);

            if (payment is null)
                throw new NotFoundException(nameof(Payment), request.PaymentId);

            if (payment.UserId != currentUser.GetRequiredUserId())
                throw new NotFoundException(nameof(Payment), request.PaymentId);

            if (payment.Method != PaymentMethod.Cash || payment.Type != PaymentType.OrderPayment)
                throw new BadRequestException("هذه العملية مخصصة للدفع النقدي للطلبات فقط.");

            if (payment.Status != PaymentStatus.Pending)
                throw new BadRequestException("لا يمكن إعادة إرسال رمز التحقق لدفعة تمت معالجتها.");

            // إذا كان الرمز الحالي صالحاً نعيد إرساله بدلاً من توليد رمز جديد.
            if (!string.IsNullOrWhiteSpace(payment.CashOtpCode) &&
                payment.CashOtpExpiresAt is not null &&
                SystemClock.UtcNow <= payment.CashOtpExpiresAt.Value)
            {
                await CreatePaymentCommandHandler.SendCashCodeAsync(
                    payment,
                    notificationService,
                    isReissue: true);

                return new CashPaymentCodeDto
                {
                    PaymentId = payment.PaymentId,
                    Code = payment.CashOtpCode,
                    ExpiresAt = payment.CashOtpExpiresAt.Value
                };
            }

            var expiresAt = SystemClock.UtcNow.AddHours(PlatformPolicy.CashOtpLifetimeHours);
            payment.ReissueCashConfirmationCode(CashOtpGenerator.Generate(), expiresAt);

            await unitOfWork.CompleteAsync(cts);

            await CreatePaymentCommandHandler.SendCashCodeAsync(
                payment,
                notificationService,
                isReissue: true);

            return new CashPaymentCodeDto
            {
                PaymentId = payment.PaymentId,
                Code = payment.CashOtpCode!,
                ExpiresAt = expiresAt
            };
        }
    }
}
