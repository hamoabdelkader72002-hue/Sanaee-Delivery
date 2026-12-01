using FluentValidation;

namespace Core.Application.Features.Payments.Commands.RefundPayment
{
    public class RefundPaymentCommandValidator : AbstractValidator<RefundPaymentCommand>
    {
        public RefundPaymentCommandValidator()
        {
            RuleFor(p => p.PaymentId)
                .NotEmpty().WithMessage("معرّف الدفعة مطلوب.");
        }
    }
}
