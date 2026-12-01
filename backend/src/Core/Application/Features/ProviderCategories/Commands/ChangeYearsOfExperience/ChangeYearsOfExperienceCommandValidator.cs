

using FluentValidation;

namespace Core.Application.Features.ProviderCategories.Commands.ChangeYearsOfExperience
{
    public class ChangeYearsOfExperienceCommandValidator : AbstractValidator<ChangeYearsOfExperienceCommand>
    {
        public ChangeYearsOfExperienceCommandValidator()
        {
            RuleFor(pc => pc.ProviderCategoryId)
                .NotEmpty().WithMessage("معرّف تصنيف المزوّد مطلوب.");


            RuleFor(pc => pc.YearsOfExperience)
                .NotEmpty().WithMessage("سنوات الخبرة مطلوبة.");
        }
    }
}
