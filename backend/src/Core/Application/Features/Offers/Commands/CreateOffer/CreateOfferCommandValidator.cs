using Core.Domain.Time;


using FluentValidation;

namespace Core.Application.Features.Offers.Commands.CreateOffer
{
    public class CreateOfferCommandValidator : AbstractValidator<CreateOfferCommand>
    {
        public CreateOfferCommandValidator()
        {
            RuleFor(o => o.dto.orderId)
                .NotEmpty().WithMessage("معرف الطلب مطلوب");

            RuleFor(o => o.dto.laborCost)
                .NotEmpty().WithMessage("المصنعية مطلوبة")
                .GreaterThan(0).WithMessage("المصنعية يجب ان تكون اكبر من الصفر");

            RuleFor(o => o.dto.materialCost)
                .GreaterThanOrEqualTo(0).WithMessage("تكلفة المواد لا يمكن أن تكون سالبة.")
                .When(x => x.dto.materialCost.HasValue);

            RuleFor(o => o.dto.arrivalTime)
                .Must(arrivalTime => arrivalTime > SystemClock.UtcNow)
                .WithMessage("وقت الوصول يجب أن يكون في المستقبل.");
        }
    }
}
