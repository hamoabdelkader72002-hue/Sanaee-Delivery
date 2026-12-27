using FluentValidation;

namespace Core.Application.Features.Auth.Commands.Logout
{
    public class LogoutCommandValidator : AbstractValidator<LogoutCommand>
    {
        public LogoutCommandValidator()
        {
            RuleFor(l => l.RefreshToken)
                .NotEmpty().WithMessage("رمز التجديد مطلوب.")
                .MaximumLength(512).WithMessage("رمز التجديد غير صالح.");
        }
    }
}