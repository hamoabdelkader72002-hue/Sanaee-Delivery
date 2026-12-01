using FluentValidation;

namespace Core.Application.Features.Payments.Commands.ConfirmCashPayment
{
    public class ConfirmCashPaymentCommandValidator : AbstractValidator<ConfirmCashPaymentCommand>
    {
        public ConfirmCashPaymentCommandValidator()
        {
            RuleFor(p => p.PaymentId)
                .NotEmpty().WithMessage("رقم الدفعة مطلوب.");

            RuleFor(p => p.Code)
                .NotEmpty().WithMessage("رمز التحقق مطلوب.")
                .Matches(@"^\d{6}$").WithMessage("رمز التحقق يجب أن يكون 6 أرقام.");
        }
    }
}
