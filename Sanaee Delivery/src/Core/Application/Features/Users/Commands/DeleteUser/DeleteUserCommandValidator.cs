using FluentValidation;

namespace Core.Application.Features.Users.Commands.DeleteUser
{
    public class DeleteUserCommandValidator : AbstractValidator<DeleteUserCommand>
    {
        public DeleteUserCommandValidator()
        {
            RuleFor(c => c.UserId)
                .NotEmpty().WithMessage("معرّف المستخدم مطلوب.");

            RuleFor(w => w.IpAddress)
               .NotEmpty().WithMessage("عنوان IP مطلوب.");

            RuleFor(w => w.UserAgent)
               .NotEmpty().WithMessage("وكيل المستخدم مطلوب.");
        }
    }
}
