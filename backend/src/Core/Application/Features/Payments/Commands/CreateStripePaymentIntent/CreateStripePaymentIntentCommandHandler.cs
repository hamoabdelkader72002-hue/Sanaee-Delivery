using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Payments;
using Core.Application.Features.Payments.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Payments.Commands.CreateStripePaymentIntent
{
    public sealed class CreateStripePaymentIntentCommandHandler(
        IUnitOfWork unitOfWork,
        IExternalPaymentGateway paymentGateway,
        ICurrentUserService currentUser)
        : IRequestHandler<CreateStripePaymentIntentCommand, StripePaymentIntentDto>
    {
        public async Task<StripePaymentIntentDto> Handle(
            CreateStripePaymentIntentCommand request,
            CancellationToken cts)
        {
            var payment = await unitOfWork.Repository<Payment>()
                .GetByIdAsync(request.PaymentId, cts);

            if (payment is null)
                throw new NotFoundException(nameof(Payment), request.PaymentId);

            if (payment.UserId != currentUser.GetRequiredUserId())
                throw new NotFoundException(nameof(Payment), request.PaymentId);

            if (payment.Method != PaymentMethod.CreditCard)
                throw new BadRequestException("هذه الدفعة ليست دفعة بطاقة إلكترونية.");

            if (payment.Status != PaymentStatus.Pending)
                throw new BadRequestException("لا يمكن إنشاء عملية Stripe لدفعة ليست معلّقة.");

            if (!paymentGateway.Supports(PaymentMethod.CreditCard))
                throw new BadRequestException("بوابة الدفع الحالية لا تدعم البطاقات.");

            ExternalPaymentIntent intent;

            if (!string.IsNullOrWhiteSpace(payment.ExternalPaymentId))
            {
                // إعادة الطلب لنفس الدفعة تُرجع نفس PaymentIntent بدل إنشاء واحد جديد.
                intent = await paymentGateway.GetPaymentIntentAsync(
                    payment.ExternalPaymentId,
                    cts);
            }
            else
            {
                intent = await paymentGateway.CreatePaymentIntentAsync(
                    new ExternalPaymentIntentRequest(
                        payment.PaymentId,
                        payment.UserId,
                        payment.OrderId,
                        payment.Type,
                        payment.Amount),
                    cts);

                payment.AttachExternalPayment(intent.PaymentIntentId);
                await unitOfWork.CompleteAsync(cts);
            }

            return new StripePaymentIntentDto(
                payment.PaymentId,
                intent.PaymentIntentId,
                intent.ClientSecret,
                intent.PublishableKey,
                intent.Amount,
                intent.Currency);
        }
    }
}
