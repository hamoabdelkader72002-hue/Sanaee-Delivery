

using FluentValidation;

namespace Core.Application.Features.Providers.Queries.GetAllProviders
{
    public class GetAllProvidersQueryValidator : AbstractValidator<GetAllProvidersQuery>
    {
        public GetAllProvidersQueryValidator()
        {
            RuleFor(x => x.PageNumber)
                .GreaterThanOrEqualTo(1)
                .WithMessage("رقم الصفحة يجب أن يكون 1 على الأقل.");

            RuleFor(x => x.PageSize)
                .InclusiveBetween(1, 100)
                .WithMessage("حجم الصفحة يجب أن يكون بين 1 و100.");

            RuleFor(x => x.SearchTerm)
                .MaximumLength(200)
                .When(x => x.SearchTerm is not null)
                .WithMessage("نص البحث يجب ألا يتجاوز 200 حرف.");

            RuleFor(x => x.CategoryId)
                .GreaterThan(0)
                .When(x => x.CategoryId.HasValue)
                .WithMessage("معرّف التصنيف يجب أن يكون أكبر من صفر.");

            RuleFor(x => x)
                .Must(x => !x.FromDate.HasValue ||
                           !x.ToDate.HasValue ||
                           x.FromDate.Value.Date <= x.ToDate.Value.Date)
                .WithMessage("تاريخ البداية يجب أن يكون قبل تاريخ النهاية أو مساويًا له.");
        }
    }
}
