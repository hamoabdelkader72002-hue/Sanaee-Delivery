using FluentValidation;

namespace Core.Application.Features.Payments.Commands.MarkPaymentAsFailed
{
    public class MarkPaymentAsFailedCommandValidator : AbstractValidator<MarkPaymentAsFailedCommand>
    {
        public MarkPaymentAsFailedCommandValidator()
        {
            RuleFor(p => p.PaymentId)
                .NotEmpty().WithMessage("معرّف الدفعة مطلوب.");
        }
    }
}
