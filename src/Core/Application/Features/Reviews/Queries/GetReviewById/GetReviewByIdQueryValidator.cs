using FluentValidation;

namespace Core.Application.Features.Reviews.Queries.GetReviewById
{
    public class GetReviewByIdQueryValidator : AbstractValidator<GetReviewByIdQuery>
    {
        public GetReviewByIdQueryValidator()
        {
            RuleFor(r => r.ReviewId)
                .NotEmpty().WithMessage("معرّف التقييم مطلوب.");
        }
    }
}
