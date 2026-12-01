using FluentValidation;

namespace Core.Application.Features.WalletTransactions.Commands.CreateWalletTransaction
{
    public class CreateWalletTransactionCommandValidator : AbstractValidator<CreateWalletTransactionCommand>
    {
        public CreateWalletTransactionCommandValidator()
        {
            RuleFor(wt => wt.Amount)
                .GreaterThan(0).WithMessage("المبلغ يجب أن يكون أكبر من الصفر.");

            RuleFor(wt => wt.Type)
                .IsInEnum().WithMessage("نوع المعاملة غير صالح.")
                .NotEmpty().WithMessage("نوع المعاملة مطلوب.");

            RuleFor(wt => wt.Description)
                .NotEmpty().WithMessage("الوصف مطلوب.");

            RuleFor(wt => wt.WalletId)
                .NotEmpty().WithMessage("معرّف المحفظة مطلوب.");
        }
    }
}
