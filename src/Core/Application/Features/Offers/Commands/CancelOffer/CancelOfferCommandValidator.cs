
using FluentValidation;

namespace Core.Application.Features.Offers.Commands.CancelOffer
{
    public class CancelOfferCommandValidator : AbstractValidator<CancelOfferCommand>
    {
        public CancelOfferCommandValidator()
        {
            RuleFor(o => o.OfferId)
                .NotEmpty().WithMessage("معرّف العرض مطلوب.");
        }
    }
}
