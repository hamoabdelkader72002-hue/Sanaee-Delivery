using FluentValidation;

namespace Core.Application.Features.Payments.Commands.DisputePayment
{
    public class DisputePaymentCommandValidator : AbstractValidator<DisputePaymentCommand>
    {
        public DisputePaymentCommandValidator()
        {
            RuleFor(p => p.PaymentId)
                .NotEmpty().WithMessage("رقم الدفعة مطلوب.");

            RuleFor(p => p.UserId)
                .NotEmpty().WithMessage("رقم العميل مطلوب.");

            RuleFor(p => p.Reason)
                .NotEmpty().WithMessage("سبب الاعتراض مطلوب.")
                .MinimumLength(5).WithMessage("يرجى كتابة سبب واضح للاعتراض.")
                .MaximumLength(500).WithMessage("سبب الاعتراض طويل جداً.");
        }
    }
}
