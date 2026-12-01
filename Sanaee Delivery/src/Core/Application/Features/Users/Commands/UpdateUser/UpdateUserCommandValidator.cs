using FluentValidation;

namespace Core.Application.Features.Users.Commands.UpdateUser
{
    public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
    {
        public UpdateUserCommandValidator()
        {
            RuleFor(u => u.User.FirstName)
                .MaximumLength(50).WithMessage("الاسم الأول يجب ألا يتجاوز 50 حرفًا.");

            RuleFor(u => u.User.LastName)
                .MaximumLength(50).WithMessage("اسم العائلة يجب ألا يتجاوز 50 حرفًا.");

            RuleFor(u => u.User.Email)
                .MaximumLength(150).WithMessage("البريد الإلكتروني يجب ألا يتجاوز 150 حرفًا.");
        }
    }
}
