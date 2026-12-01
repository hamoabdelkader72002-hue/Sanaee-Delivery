using FluentValidation;

namespace Core.Application.Features.Wallets.Commands.AdminWalletOperations
{
    public class AdjustWalletBalanceCommandValidator : AbstractValidator<AdjustWalletBalanceCommand>
    {
        public AdjustWalletBalanceCommandValidator()
        {
            RuleFor(x => x.WalletId)
                .NotEmpty().WithMessage("معرّف المحفظة مطلوب.");

            RuleFor(x => x.Amount)
                .GreaterThan(0).WithMessage("المبلغ يجب أن يكون أكبر من صفر.");

            RuleFor(x => x.AdminId)
                .NotEmpty().WithMessage("معرّف المسؤول مطلوب.");

            RuleFor(x => x.Note)
                .MaximumLength(200).WithMessage("الملاحظة يجب ألا تتجاوز 200 حرف.");
        }
    }
}
