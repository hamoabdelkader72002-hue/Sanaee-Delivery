
using FluentValidation;

namespace Core.Application.Features.Offers.Queries.GetAllOffersForOrder
{
    public class GetAllOffersForOrderQueryValidator : AbstractValidator<GetAllOffersForOrderQuery>
    {
        public GetAllOffersForOrderQueryValidator()
        {
            RuleFor(o => o.OrderId)
                .NotEmpty().WithMessage("معرّف الطلب مطلوب.");
        }
    }
}
