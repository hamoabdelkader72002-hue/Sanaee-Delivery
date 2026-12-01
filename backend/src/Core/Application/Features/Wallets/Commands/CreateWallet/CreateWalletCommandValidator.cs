
using FluentValidation;

namespace Core.Application.Features.Wallets.Commands.CreateWallet
{
    public class CreateWalletCommandValidator : AbstractValidator<CreateWalletCommand>
    {
        public CreateWalletCommandValidator()
        {
            RuleFor(w => w.UserId)
                .NotEmpty().WithMessage("معرّف المستخدم مطلوب.");
        }
    }
}
