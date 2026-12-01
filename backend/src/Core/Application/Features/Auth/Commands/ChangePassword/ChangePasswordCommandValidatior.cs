using FluentValidation;


namespace Core.Application.Features.Auth.Commands.ChangePassword
{
    public class ChangePasswordCommandValidatior : AbstractValidator<ChangePasswordCommand>
    {
        public ChangePasswordCommandValidatior()
        {
            RuleFor(u => u.UserId)
                .NotEmpty().WithMessage("معرّف العميل يجب أن يكون أكبر من صفر.");

            RuleFor(u => u.NewPassword)
                .NotEmpty().WithMessage("كلمة المرور الجديدة مطلوبة.");

        }
    }
}
