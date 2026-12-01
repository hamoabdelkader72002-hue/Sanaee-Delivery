using FluentValidation;

namespace Core.Application.Features.Reviews.Queries.GetReviewsByRevieweeIdPaged
{
    public class GetReviewsByRevieweeIdPagedQueryValidator : AbstractValidator<GetReviewsByRevieweeIdPagedQuery>
    {
        public GetReviewsByRevieweeIdPagedQueryValidator()
        {
            RuleFor(r => r.RevieweeId)
                .GreaterThan(0).WithMessage("معرّف المستخدم المُقيَّم مطلوب.");

            RuleFor(r => r.PageNumber)
                .GreaterThanOrEqualTo(1).WithMessage("رقم الصفحة يجب أن يكون 1 على الأقل.");

            RuleFor(r => r.PageSize)
                .InclusiveBetween(1, 100).WithMessage("حجم الصفحة يجب أن يكون بين 1 و100.");
        }
    }
}
