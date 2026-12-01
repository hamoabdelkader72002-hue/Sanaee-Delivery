using FluentValidation;

namespace Core.Application.Features.WalletTransactions.Queries.GetAllTransactionsByWalletId
{
    public class GetAllWalletTransactionsByWalletIdQueryValidator : AbstractValidator<GetAllTransactionsByWalletIdQuery>
    {
        public GetAllWalletTransactionsByWalletIdQueryValidator()
        {
            RuleFor(wt => wt.WalletId)
                .NotEmpty().WithMessage("معرّف المحفظة مطلوب.");

            RuleFor(x => x.ToDate)
                .GreaterThanOrEqualTo(x => x.FromDate!.Value)
                .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
                .WithMessage("تاريخ النهاية يجب أن يكون بعد تاريخ البداية أو مساويًا له.");
        }
    }
}
