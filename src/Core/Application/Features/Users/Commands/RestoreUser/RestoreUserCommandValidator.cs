using FluentValidation;

namespace Core.Application.Features.Users.Commands.RestoreUser
{
    public class RestoreUserCommandValidator : AbstractValidator<RestoreUserCommand>
    {
        public RestoreUserCommandValidator()
        {
            RuleFor(c => c.dto.Email)
                .NotEmpty().WithMessage("البريد الإلكتروني مطلوب.");

            RuleFor(c => c.dto.Password)
                .NotEmpty().WithMessage("كلمة المرور مطلوبة.");

            RuleFor(c => c.UserId)
                .NotEmpty().WithMessage("معرّف المستخدم مطلوب.");

            RuleFor(w => w.IpAddress)
               .NotEmpty().WithMessage("معرّف عنوان IP مطلوب.");

            RuleFor(w => w.UserAgent)
               .NotEmpty().WithMessage("معرّف وكيل المستخدم مطلوب.");
        }
    }
}
