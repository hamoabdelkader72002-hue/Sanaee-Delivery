using Core.Domain.Time;
using FluentValidation;

namespace Core.Application.Features.Orders.Commands.CreateOrder
{
    public class CreatedOrderCommandValidator : AbstractValidator<CreatedOrderCommand>
    {
        public CreatedOrderCommandValidator()
        {
            RuleFor(o => o.dto.ProblemDescription)
                .NotEmpty().WithMessage("وصف المشكلة مطلوب.")
                .Must(description => !string.IsNullOrWhiteSpace(description))
                .WithMessage("وصف المشكلة لا يمكن أن يكون مسافات فارغة.")
                .MaximumLength(1000).WithMessage("وصف المشكلة لا يمكن أن يتجاوز 1000 حرف.");

            RuleFor(o => o.dto.CategoryId)
                .GreaterThan(0).WithMessage("التصنيف مطلوب.");

            RuleFor(o => o.dto.AddressId)
                .GreaterThan(0).WithMessage("العنوان مطلوب.");

            RuleFor(o => o.UserId)
                .GreaterThan(0).WithMessage("المستخدم مطلوب.");

            RuleFor(o => o.dto.VisitingTime)
                .Must(BeAReasonableFutureTime)
                .When(o => o.dto.VisitingTime.HasValue)
                .WithMessage("وقت الزيارة يجب أن يكون في المستقبل وخلال سنة على الأكثر.");
        }

        private static bool BeAReasonableFutureTime(DateTime? visitingTime)
        {
            if (visitingTime is null)
                return true;

            var now = SystemClock.UtcNow;
            return visitingTime.Value > now && visitingTime.Value <= now.AddYears(1);
        }
    }
}
