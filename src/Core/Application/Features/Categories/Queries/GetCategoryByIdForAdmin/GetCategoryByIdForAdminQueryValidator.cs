using FluentValidation;

namespace Core.Application.Features.Categories.Queries.GetCategoryByIdForAdmin
{
    public class GetCategoryByIdForAdminQueryValidator : AbstractValidator<GetCategoryByIdForAdminQuery>
    {
        public GetCategoryByIdForAdminQueryValidator()
        {
            RuleFor(c => c.CategoryId)
                .NotEmpty().WithMessage("معرّف التصنيف مطلوب.");
        }
    }
}
