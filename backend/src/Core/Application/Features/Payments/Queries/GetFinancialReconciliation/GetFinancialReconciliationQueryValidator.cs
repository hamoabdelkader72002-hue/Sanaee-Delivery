using FluentValidation;

namespace Core.Application.Features.Payments.Queries.GetFinancialReconciliation
{
    public class GetFinancialReconciliationQueryValidator : AbstractValidator<GetFinancialReconciliationQuery>
    {
        public GetFinancialReconciliationQueryValidator()
        {
            RuleFor(x => x.ToDate)
                .GreaterThanOrEqualTo(x => x.FromDate!.Value)
                .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
                .WithMessage("تاريخ النهاية يجب أن يكون بعد تاريخ البداية أو مساويًا له.");
        }
    }
}
