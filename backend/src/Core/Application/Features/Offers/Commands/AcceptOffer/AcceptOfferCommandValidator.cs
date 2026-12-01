

using FluentValidation;

namespace Core.Application.Features.Offers.Commands.AcceptOffer
{
    public class AcceptOfferCommandValidator : AbstractValidator<AcceptOfferCommand>
    {
        public AcceptOfferCommandValidator()
        {
            RuleFor(o => o.OfferId)
                .NotEmpty().WithMessage("معرّف العرض مطلوب.");
        }
    }
}
