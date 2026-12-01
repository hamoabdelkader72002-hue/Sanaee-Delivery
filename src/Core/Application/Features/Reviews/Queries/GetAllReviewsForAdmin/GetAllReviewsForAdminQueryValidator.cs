using FluentValidation;

namespace Core.Application.Features.Reviews.Queries.GetAllReviewsForAdmin
{
    public class GetAllReviewsForAdminQueryValidator : AbstractValidator<GetAllReviewsForAdminQuery>
    {
        public GetAllReviewsForAdminQueryValidator()
        {
            RuleFor(x => x.PageNumber)
                .GreaterThanOrEqualTo(1)
                .WithMessage("رقم الصفحة يجب أن يكون 1 على الأقل.");

            RuleFor(x => x.PageSize)
                .InclusiveBetween(1, 100)
                .WithMessage("حجم الصفحة يجب أن يكون بين 1 و100.");

            RuleFor(x => x.Rating)
                .InclusiveBetween(1, 5)
                .When(x => x.Rating.HasValue)
                .WithMessage("التقييم يجب أن يكون بين 1 و5.");
        }
    }
}
