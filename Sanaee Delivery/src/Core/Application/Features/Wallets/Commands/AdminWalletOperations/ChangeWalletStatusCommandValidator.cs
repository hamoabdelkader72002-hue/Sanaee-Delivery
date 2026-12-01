using FluentValidation;

namespace Core.Application.Features.Wallets.Commands.AdminWalletOperations
{
    public class ChangeWalletStatusCommandValidator : AbstractValidator<ChangeWalletStatusCommand>
    {
        public ChangeWalletStatusCommandValidator()
        {
            RuleFor(x => x.WalletId)
                .NotEmpty().WithMessage("معرّف المحفظة مطلوب.");

            RuleFor(x => x.AdminId)
                .NotEmpty().WithMessage("معرّف المسؤول مطلوب.");

            RuleFor(x => x.IpAddress)
                .NotEmpty().WithMessage("عنوان IP مطلوب.");

            RuleFor(x => x.UserAgent)
                .NotEmpty().WithMessage("وكيل المستخدم مطلوب.");
        }
    }
}
