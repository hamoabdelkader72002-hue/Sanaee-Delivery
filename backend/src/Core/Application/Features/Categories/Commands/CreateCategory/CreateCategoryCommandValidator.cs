

using FluentValidation;

namespace Core.Application.Features.Categories.Commands.CreateCategory
{
    public class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
    {
        public CreateCategoryCommandValidator()
        {
            RuleFor(c => c.Name)
                .MaximumLength(100).WithMessage("الطول تجاوز الحد المسموح.")
                .NotEmpty().WithMessage("الاسم مطلوب.");

            RuleFor(c => c.Description)
                .MaximumLength(500).WithMessage("الطول تجاوز الحد المسموح.");
        }
    }
}
