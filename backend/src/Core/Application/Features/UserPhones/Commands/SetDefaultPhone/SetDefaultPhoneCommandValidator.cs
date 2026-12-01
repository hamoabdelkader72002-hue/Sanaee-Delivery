
using FluentValidation;

namespace Core.Application.Features.UserPhones.Commands.SetDefaultPhone
{
    public class SetDefaultPhoneCommandValidator : AbstractValidator<SetDefaultPhoneCommand>
    {
        public SetDefaultPhoneCommandValidator()
        {
            RuleFor(up => up.PhoneId)
                .NotEmpty().WithMessage("معرّف الهاتف مطلوب.");

            RuleFor(up => up.UserId)
                .NotEmpty().WithMessage("معرّف المستخدم مطلوب.");
        }
    }
}
