using FluentValidation;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Core.Application.Features.CancellationReasons.Commands.DeactivateCacelationReason
{
    public class DeactivateCancelationReasonCommandValidator : AbstractValidator<DeactivateCancelationReasonCommand>
    {
        public DeactivateCancelationReasonCommandValidator()
        {
            RuleFor(cr => cr.ReasonId)
                .NotEmpty().WithMessage("معرّف السبب مطلوب.");
        }
    }
}
