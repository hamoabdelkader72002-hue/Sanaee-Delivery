

using FluentValidation;

namespace Core.Application.Features.Offers.Queries.GetOfferById
{
    public class GetOfferByIdQueryValidator : AbstractValidator<GetOfferByIdQuery>
    {
        public GetOfferByIdQueryValidator()
        {
            RuleFor(o => o.OfferId)
                .NotEmpty().WithMessage("معرّف العرض مطلوب.");
        }
    }
}
