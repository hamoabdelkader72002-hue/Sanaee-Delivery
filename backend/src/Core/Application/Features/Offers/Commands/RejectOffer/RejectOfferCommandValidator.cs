

using FluentValidation;

namespace Core.Application.Features.Offers.Commands.RejectOffer
{
    public class RejectOfferCommandValidator : AbstractValidator<RejectOfferCommand>
    {
        public RejectOfferCommandValidator()
        {
            RuleFor(o => o.OfferId)
                .NotEmpty().WithMessage("معرّف العرض مطلوب.");
        }
    }
}
