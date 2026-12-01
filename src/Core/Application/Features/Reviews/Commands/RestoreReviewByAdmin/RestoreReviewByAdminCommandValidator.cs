using FluentValidation;

namespace Core.Application.Features.Reviews.Commands.RestoreReviewByAdmin
{
    public class RestoreReviewByAdminCommandValidator : AbstractValidator<RestoreReviewByAdminCommand>
    {
        public RestoreReviewByAdminCommandValidator()
        {
            RuleFor(r => r.ReviewId)
                .NotEmpty().WithMessage("معرّف التقييم مطلوب.");
        }
    }
}
