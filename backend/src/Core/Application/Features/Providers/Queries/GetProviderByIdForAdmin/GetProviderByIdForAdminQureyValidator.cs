using FluentValidation;

namespace Core.Application.Features.Providers.Queries.GetProviderByIdForAdmin
{
    public class GetProviderByIdForAdminQureyValidator : AbstractValidator<GetProviderByIdForAdminQurey>
    {
        public GetProviderByIdForAdminQureyValidator()
        {
            RuleFor(pc => pc.ProviderId)
                .NotEmpty().WithMessage("معرّف المزوّد مطلوب.");
        }
    }
}
