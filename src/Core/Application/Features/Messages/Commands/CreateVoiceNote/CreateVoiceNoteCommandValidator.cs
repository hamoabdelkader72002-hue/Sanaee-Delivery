using FluentValidation;

namespace Core.Application.Features.Messages.Commands.CreateVoiceNote
{
    public class CreateVoiceNoteCommandValidator : AbstractValidator<CreateVoiceNoteCommand>
    {
        public CreateVoiceNoteCommandValidator()
        {
            RuleFor(m => m.SenderId)
                .NotEmpty().WithMessage("معرّف المرسل مطلوب.");

            RuleFor(m => m.dto.RecipientId)
                .NotEmpty().WithMessage("معرّف المستلم مطلوب.");

            RuleFor(m => m.dto.OrderId)
                .NotEmpty().WithMessage("معرّف الطلب مطلوب.");

            RuleFor(m => m.dto.AttachmentUrl)
                .NotEmpty().WithMessage("رابط المرفق مطلوب.");

            RuleFor(m => m.dto.DurationInSeconds)
                .NotEmpty().WithMessage("المدة بالثواني مطلوبة.");
        }
    }
}
