using FluentValidation;

namespace Core.Application.Features.Payments.Commands.CreatePaymentComplaint
{
    public class CreatePaymentComplaintCommandValidator : AbstractValidator<CreatePaymentComplaintCommand>
    {
        public CreatePaymentComplaintCommandValidator()
        {
            RuleFor(c => c.PaymentId)
                .GreaterThan(0).WithMessage("معرّف الدفعة غير صالح.");

            RuleFor(c => c.UserId)
                .GreaterThan(0).WithMessage("معرّف المستخدم غير صالح.");

            RuleFor(c => c.Reason)
                .NotEmpty().WithMessage("سبب الشكوى مطلوب.")
                .MaximumLength(1000).WithMessage("سبب الشكوى يجب ألا يتجاوز 1000 حرف.");
        }
    }
}