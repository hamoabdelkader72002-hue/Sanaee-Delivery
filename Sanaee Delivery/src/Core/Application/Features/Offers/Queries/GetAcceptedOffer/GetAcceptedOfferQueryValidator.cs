

using Core.Application.Features.Offers.Queries.GetAcceptedOffer;
using FluentValidation;

namespace Application.Features.Offers.Queries.GetAcceptedOffer
{
    public class GetAcceptedOfferQueryValidator : AbstractValidator<GetAcceptedOfferQuery>
    {
        public GetAcceptedOfferQueryValidator()
        {
            RuleFor(o => o.OrderId)
                .NotEmpty().WithMessage("معرّف الطلب مطلوب.");
        }
    }
}
