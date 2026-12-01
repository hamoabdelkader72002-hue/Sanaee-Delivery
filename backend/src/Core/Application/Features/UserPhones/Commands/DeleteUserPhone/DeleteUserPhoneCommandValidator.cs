
using FluentValidation;

namespace Core.Application.Features.UserPhones.Commands.DeleteUserPhone
{
    public class DeleteUserPhoneCommandValidator : AbstractValidator<DeleteUserPhoneCommand>
    {
        public DeleteUserPhoneCommandValidator()
        {
            RuleFor(up => up.UserId)
                .NotEmpty().WithMessage("معرّف المستخدم مطلوب.");

            RuleFor(up => up.PhoneId)
                .NotEmpty().WithMessage("معرّف الهاتف مطلوب.");
        }
    }
}
