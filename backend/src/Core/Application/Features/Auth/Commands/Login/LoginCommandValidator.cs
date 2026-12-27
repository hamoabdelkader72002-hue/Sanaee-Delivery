using FluentValidation;

namespace Core.Application.Features.Auth.Commands.Login
{
    public class LoginCommandValidator : AbstractValidator<LoginCommand>
    {
        public LoginCommandValidator()
        {
            RuleFor(l => l.EmailOrPhone)
                .NotEmpty().WithMessage("البريد الالكتروني او الهاتف مطلوب")
                .MaximumLength(150).WithMessage("البريد الاكتروني او الهاتف يتعدي الحد المسموح");

            RuleFor(l => l.Password)
                .NotEmpty().WithMessage("الرقم السري مطلوب");
        }
    }
}
