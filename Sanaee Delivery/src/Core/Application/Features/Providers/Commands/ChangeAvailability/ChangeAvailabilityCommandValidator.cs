

using FluentValidation;

namespace Core.Application.Features.Providers.Commands.ChangeAvailability
{
    public class ChangeAvailabilityCommandValidator : AbstractValidator<ChangeAvailabilityCommand>
    {
        public ChangeAvailabilityCommandValidator()
        {
            RuleFor(p => p.ProviderId)
                .NotEmpty().WithMessage("معرّف المزوّد مطلوب.");
        }
    }
}
