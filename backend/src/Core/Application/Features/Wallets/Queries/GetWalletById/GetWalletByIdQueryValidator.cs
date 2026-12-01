

using FluentValidation;

namespace Core.Application.Features.Wallets.Queries.GetWalletById
{
    public class GetWalletByIdQueryValidator : AbstractValidator<GetWalletByIdQuery>
    {
        public GetWalletByIdQueryValidator()
        {
            RuleFor(w => w.WalletId)
                .NotEmpty().WithMessage("معرّف المحفظة مطلوب.");

            RuleFor(w => w.UserId)
                .NotEmpty().WithMessage("معرّف المستخدم مطلوب.");
        }
    }
}
