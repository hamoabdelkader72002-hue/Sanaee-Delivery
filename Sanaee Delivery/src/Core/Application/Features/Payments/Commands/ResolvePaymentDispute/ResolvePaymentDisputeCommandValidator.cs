using FluentValidation;

namespace Core.Application.Features.Payments.Commands.ResolvePaymentDispute
{
    public class ResolvePaymentDisputeCommandValidator : AbstractValidator<ResolvePaymentDisputeCommand>
    {
        public ResolvePaymentDisputeCommandValidator()
        {
            RuleFor(p => p.PaymentId)
                .NotEmpty().WithMessage("رقم الدفعة مطلوب.");

            RuleFor(p => p.AdminId)
                .NotEmpty().WithMessage("رقم المشرف مطلوب.");

            RuleFor(p => p.Note)
                .MaximumLength(500).WithMessage("الملاحظات طويلة جداً.");
        }
    }
}
