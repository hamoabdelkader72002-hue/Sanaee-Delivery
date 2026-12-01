
using FluentValidation;

namespace Core.Application.Features.Wallets.Commands.ActivateWallet
{
    public class ActivateWalletCommandValidator : AbstractValidator<ActivateWalletCommand>
    {
        public ActivateWalletCommandValidator()
        {
            RuleFor(w => w.WalletId)
                .NotEmpty().WithMessage("معرّف المحفظة مطلوب.");

            RuleFor(w => w.UserId)
                .NotEmpty().WithMessage("معرّف المستخدم مطلوب.");


            RuleFor(w => w.IpAddress)
               .NotEmpty().WithMessage("معرّف المستخدم مطلوب.");

            RuleFor(w => w.UserAgent)
               .NotEmpty().WithMessage("معرّف المستخدم مطلوب.");
        }
    }
}
