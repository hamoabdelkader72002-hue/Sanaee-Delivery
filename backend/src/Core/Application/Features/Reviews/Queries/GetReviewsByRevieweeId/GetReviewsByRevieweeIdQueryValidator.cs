using FluentValidation;

namespace Core.Application.Features.Reviews.Queries.GetReviewsByRevieweeId
{
    public class GetReviewsByRevieweeIdQueryValidator : AbstractValidator<GetReviewsByRevieweeIdQuery>
    {
        public GetReviewsByRevieweeIdQueryValidator()
        {
            RuleFor(r => r.RevieweeId)
                .NotEmpty().WithMessage("معرّف المستخدم المُقيَّم مطلوب.");
        }
    }
}
