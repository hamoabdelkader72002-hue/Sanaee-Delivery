using FluentValidation;

namespace Core.Application.Features.Reviews.Commands.UpdateReview
{
    public class UpdateReviewCommandValidator : AbstractValidator<UpdateReviewCommand>
    {
        public UpdateReviewCommandValidator()
        {
            RuleFor(r => r.ReviewId)
                .GreaterThan(0).WithMessage("معرّف التقييم مطلوب.");

            RuleFor(r => r.ReviewerId)
                .GreaterThan(0).WithMessage("معرّف المُقيِّم مطلوب.");

            RuleFor(r => r.Rating)
                .InclusiveBetween(1, 5)
                .When(r => r.Rating.HasValue)
                .WithMessage("التقييم يجب أن يكون بين 1 و5.");

            RuleFor(r => r.Comment)
                .MaximumLength(1000).WithMessage("التعليق تجاوز الحد المسموح.");
        }
    }
}
