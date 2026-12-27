

using FluentValidation;

namespace Core.Application.Features.ProviderDocuments.Commands.ChangeDocumentStatus
{
    public class ChangeDocumentStatusCommandValidator : AbstractValidator<ChangeDocumentStatusCommand>
    {
        public ChangeDocumentStatusCommandValidator()
        {
            RuleFor(d => d.dto.DocumentId)
                .NotEmpty().WithMessage("معرّف المزوّد مطلوب.");

            RuleFor(d => d.dto.status)
                .IsInEnum().WithMessage("حالة المستند غير صالحة.");

            RuleFor(d => d.AdminId)
                .NotNull().WithMessage("معرّف المسؤول مطلوب.")
                .GreaterThan(0).WithMessage("معرّف المسؤول يجب أن يكون أكبر من صفر.");
        }
    }
}
