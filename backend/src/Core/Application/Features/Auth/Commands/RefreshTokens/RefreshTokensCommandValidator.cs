using FluentValidation;

namespace Core.Application.Features.Auth.Commands.RefreshTokens
{
    public class RefreshTokensCommandValidator : AbstractValidator<RefreshTokensCommand>
    {
        public RefreshTokensCommandValidator()
        {
            RuleFor(r => r.RefreshToken)
                .NotEmpty().WithMessage("رمز التجديد مطلوب.")
                .MaximumLength(512).WithMessage("رمز التجديد غير صالح.");
        }
    }
}