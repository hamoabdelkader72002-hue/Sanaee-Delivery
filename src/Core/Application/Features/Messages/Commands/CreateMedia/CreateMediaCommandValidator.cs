using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace Core.Application.Features.Messages.Commands.CreateMedia
{
    public class CreateMediaCommandValidator : AbstractValidator<CreateMediaCommand>
    {
        public CreateMediaCommandValidator()
        {
            RuleFor(m => m.SenderId)
                .NotEmpty().WithMessage("معرّف المرسل مطلوب.");

            RuleFor(m => m.dto.RecipientId)
                .NotEmpty().WithMessage("معرّف المستلم مطلوب.");

            RuleFor(m => m.dto.Type)
                .NotEmpty().WithMessage("نوع الرسالة مطلوب.");

            RuleFor(m => m.dto.AttachmentUrl)
                .NotEmpty().WithMessage("رابط المرفق مطلوب.");

            RuleFor(m => m.dto.Content)
                .MaximumLength(1000).WithMessage("النص تجاوز الحد المسموح.");


        }
    }
}
