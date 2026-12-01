

using FluentValidation;

namespace Core.Application.Features.Wallets.Commands.Deposit
{
    public class DepositCommandValidator : AbstractValidator<DepositCommand>
    {
        public DepositCommandValidator()
        {
            RuleFor(w => w.dto.WalletId)
                .NotEmpty().WithMessage("معرّف المحفظة مطلوب.");

            RuleFor(w => w.dto.Amount)
                .NotEmpty().WithMessage("المبلغ مطلوب.");

            RuleFor(w => w.UserID)
                .NotEmpty().WithMessage("معرّف المستخدم مطلوب.");
        }
    }
}
