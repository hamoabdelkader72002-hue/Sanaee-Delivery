using FluentValidation;

namespace Core.Application.Features.Messages.Commands.CreateText
{
    public class CreateTextCommandValidator : AbstractValidator<CreateTextCommand>
    {
        public CreateTextCommandValidator()
        {
            RuleFor(m => m.SenderId)
                .NotEmpty().WithMessage("معرّف المرسل مطلوب.");

            RuleFor(m => m.dto.RecipientId)
                .NotEmpty().WithMessage("معرّف المستلم مطلوب.");

            RuleFor(m => m.dto.Content)
                .NotEmpty().WithMessage("نوع الرسالة مطلوب.")
                .MaximumLength(1000).WithMessage("النص تجاوز الحد المسموح.");

            RuleFor(m => m.dto.OrderId)
                .NotEmpty().WithMessage("معرّف الطلب مطلوب.");

        }
    }
}
