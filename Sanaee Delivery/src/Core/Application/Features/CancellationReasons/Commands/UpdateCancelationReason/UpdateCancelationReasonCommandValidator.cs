

using FluentValidation;

namespace Core.Application.Features.CancellationReasons.Commands.UpdateCancelationReason
{
    public class UpdateCancelationReasonCommandValidator : AbstractValidator<UpdateCancelationReasonCommand>
    {
        public UpdateCancelationReasonCommandValidator()
        {
            RuleFor(cr => cr.Text)
                .MaximumLength(250).WithMessage("النص تجاوز الحد المسموح.");

            RuleFor(cr => cr.ApplicableTo)
                .IsInEnum().WithMessage("نوع المستخدم غير صالح.");

            RuleFor(cr => cr.ReasonId)
                .NotEmpty().WithMessage("معرّف السبب مطلوب.");
        }
    }
}
