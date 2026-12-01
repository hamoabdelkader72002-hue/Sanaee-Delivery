using FluentValidation;

namespace Core.Application.Features.Reviews.Commands.DeleteReviewByAdmin
{
    public class DeleteReviewByAdminCommandValidator : AbstractValidator<DeleteReviewByAdminCommand>
    {
        public DeleteReviewByAdminCommandValidator()
        {
            RuleFor(r => r.ReviewId)
                .NotEmpty().WithMessage("معرّف التقييم مطلوب.");
        }
    }
}
