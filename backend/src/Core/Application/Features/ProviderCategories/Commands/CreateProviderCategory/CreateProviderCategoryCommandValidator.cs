

using FluentValidation;

namespace Core.Application.Features.ProviderCategories.Commands.CreateProviderCategory
{
    public class CreateProviderCategoryCommandValidator : AbstractValidator<CreateProviderCategoryCommand>
    {
        public CreateProviderCategoryCommandValidator()
        {
            RuleFor(pc => pc.YearsOfExperience)
                .NotEmpty().WithMessage("سنوات الخبرة مطلوبة.");

            RuleFor(pc => pc.ProviderId)
                .NotEmpty().WithMessage("معرّف المزوّد مطلوب.");

            RuleFor(pc => pc.CategoryId)
                .NotEmpty().WithMessage("معرّف التصنيف مطلوب.");

            RuleFor(pc => pc.DocumentUrl)
                .NotEmpty().WithMessage("يجب إرفاق تصريح العمل الخاص بالتصنيف.")
                .MaximumLength(500).WithMessage("رابط تصريح العمل أطول من الحد المسموح.");
        }
    }
}
