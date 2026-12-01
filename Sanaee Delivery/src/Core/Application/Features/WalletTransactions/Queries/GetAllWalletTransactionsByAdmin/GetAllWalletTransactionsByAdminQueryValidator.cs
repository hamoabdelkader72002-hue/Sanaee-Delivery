using FluentValidation;

namespace Core.Application.Features.WalletTransactions.Queries.GetAllWalletTransactionsByAdmin
{
    public class GetAllWalletTransactionsByAdminQueryValidator : AbstractValidator<GetAllWalletTransactionsByAdminQuery>
    {
        public GetAllWalletTransactionsByAdminQueryValidator()
        {
            RuleFor(x => x.PageNumber)
                .GreaterThanOrEqualTo(1)
                .WithMessage("رقم الصفحة يجب أن يكون 1 على الأقل.");

            RuleFor(x => x.PageSize)
                .InclusiveBetween(1, 100)
                .WithMessage("حجم الصفحة يجب أن يكون بين 1 و100.");

            RuleFor(x => x.ToDate)
                .GreaterThanOrEqualTo(x => x.FromDate!.Value)
                .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
                .WithMessage("تاريخ النهاية يجب أن يكون بعد تاريخ البداية أو مساويًا له.");
        }
    }
}
