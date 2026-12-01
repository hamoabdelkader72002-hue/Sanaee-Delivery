

using FluentValidation;

namespace Core.Application.Features.Wallets.Commands.Withdraw
{
    public class WithdrawCommandValidator : AbstractValidator<WithdrawCommand>
    {
        public WithdrawCommandValidator()
        {
            RuleFor(w => w.dto.WalletId)
               .NotEmpty().WithMessage("معرّف المحفظة مطلوب.");

            RuleFor(w => w.dto.Amount)
                .NotEmpty().WithMessage("المبلغ مطلوب.");

            RuleFor(w => w.UserId)
                .NotEmpty().WithMessage("معرّف المستخدم مطلوب.");
        }
    }
}
