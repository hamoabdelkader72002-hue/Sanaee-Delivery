using FluentValidation;

namespace Application.Features.CancellationReasons.Commands.CreateCancelationReason
{
    public class CreateCancelationReasonCommandValidator : AbstractValidator<CreateCancelationReasonCommand>
    {
        public CreateCancelationReasonCommandValidator()
        {
            RuleFor(cr => cr.Text)
                .NotEmpty().WithMessage("النص مطلوب.")
                .MaximumLength(250).WithMessage("النص تجاوز الحد المسموح.");

            RuleFor(cr => cr.ApplicableTo)
                .NotEmpty().WithMessage("نوع المستخدم مطلوب.")
                .IsInEnum().WithMessage("نوع المستخدم غير صالح.");
        }
    }
}
