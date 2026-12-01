using FluentValidation;

namespace Core.Application.Features.Reviews.Commands.CreateReview
{
    public class CreateReviewCommandValidator : AbstractValidator<CreateReviewCommand>
    {
        public CreateReviewCommandValidator()
        {
            RuleFor(r => r.ReviewerId)
                .GreaterThan(0).WithMessage("معرّف المُقيِّم مطلوب.");

            RuleFor(r => r.dto.Rating)
                .InclusiveBetween(1, 5).WithMessage("التقييم يجب أن يكون بين 1 و5.");

            RuleFor(r => r.dto.Comment)
                .NotEmpty().WithMessage("التعليق مطلوب.")
                .MaximumLength(1000).WithMessage("التعليق تجاوز الحد المسموح.");

            RuleFor(r => r.dto.RevieweeId)
                .GreaterThan(0).WithMessage("معرّف المستخدم المُقيَّم مطلوب.");

            RuleFor(r => r.dto.OrderId)
                .GreaterThan(0).WithMessage("معرّف الطلب مطلوب.");
        }
    }
}
