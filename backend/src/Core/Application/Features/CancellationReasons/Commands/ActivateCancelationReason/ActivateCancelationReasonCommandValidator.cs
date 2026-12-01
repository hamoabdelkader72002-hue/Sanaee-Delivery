using FluentValidation;

namespace Core.Application.Features.CancellationReasons.Commands.ActivateCancelationReason
{
    public class ActivateCancelationReasonCommandValidator : AbstractValidator<ActivateCancelationReasonCommand>
    {
        public ActivateCancelationReasonCommandValidator()
        {
            RuleFor(cr => cr.ReasonId)
                .NotEmpty().WithMessage("معرّف السبب مطلوب.");
        }
    }
}
