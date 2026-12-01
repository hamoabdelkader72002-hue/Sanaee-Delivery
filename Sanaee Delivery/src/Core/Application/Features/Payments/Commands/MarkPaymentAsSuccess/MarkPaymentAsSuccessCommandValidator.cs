using FluentValidation;

namespace Core.Application.Features.Payments.Commands.MarkPaymentAsSuccess
{
    public class MarkPaymentAsSuccessCommandValidator : AbstractValidator<MarkPaymentAsSuccessCommand>
    {
        public MarkPaymentAsSuccessCommandValidator()
        {
            RuleFor(p => p.PaymentId)
                .NotEmpty().WithMessage("معرّف الدفعة مطلوب.");

            RuleFor(p => p.TransactionReference)
                .NotEmpty().WithMessage("معرّف مرجع المعاملة مطلوب.");
        }
    }
}
