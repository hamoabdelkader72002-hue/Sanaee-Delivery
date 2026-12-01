using FluentValidation;

namespace Core.Application.Features.ProviderCategories.Queries.GetProviderCategoryById
{
    public class GetProviderCategoryByIdQueryValidator : AbstractValidator<GetProviderCategoryByIdQuery>
    {
        public GetProviderCategoryByIdQueryValidator()
        {
            RuleFor(pc => pc.ProviderCategoryId)
                .NotEmpty().WithMessage("معرّف تصنيف المزوّد مطلوب.");
        }
    }
}
