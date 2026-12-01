
using FluentValidation;

namespace Core.Application.Features.Categories.Queries.GetAllCategories
{
    public class GetAllCategoriesByAdminQueryValidator : AbstractValidator<GetAllCategoriesByAdminQuery>
    {
        public GetAllCategoriesByAdminQueryValidator()
        {
            RuleFor(x => x.PageNumber)
                .GreaterThanOrEqualTo(1)
                .WithMessage("رقم الصفحة يجب أن يكون 1 على الأقل.");

            RuleFor(x => x.PageSize)
                .InclusiveBetween(1, 100)
                .WithMessage("حجم الصفحة يجب أن يكون بين 1 و100.");
        }
    }
}
