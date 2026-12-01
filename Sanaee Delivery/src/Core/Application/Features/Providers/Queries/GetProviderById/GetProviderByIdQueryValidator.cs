

using FluentValidation;

namespace Core.Application.Features.Providers.Queries.GetProviderById
{
    public class GetProviderByIdQueryValidator : AbstractValidator<GetProviderByIdQuery>
    {
        public GetProviderByIdQueryValidator()
        {
            RuleFor(p => p.ProviderId)
                .NotEmpty().WithMessage("معرّف المزوّد مطلوب.");
        }
    }
}
