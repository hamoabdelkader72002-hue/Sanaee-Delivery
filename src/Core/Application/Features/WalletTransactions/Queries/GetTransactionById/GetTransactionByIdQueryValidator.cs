using FluentValidation;

namespace Core.Application.Features.WalletTransactions.Queries.GetTransactionById
{
    public class GetTransactionByIdQueryValidator : AbstractValidator<GetTransactionByIdQuery>
    {
        public GetTransactionByIdQueryValidator()
        {
            RuleFor(wt => wt.TransactionId)
                .NotEmpty().WithMessage("معرّف المعاملة مطلوب.");
        }
    }
}
