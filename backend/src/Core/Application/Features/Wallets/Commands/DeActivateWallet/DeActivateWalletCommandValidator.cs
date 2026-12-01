
using FluentValidation;

namespace Core.Application.Features.Wallets.Commands.DeActivateWallet
{
    public class DeActivateWalletCommandValidator : AbstractValidator<DeActivateWalletCommand>
    {
        public DeActivateWalletCommandValidator()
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
