
using FluentValidation;

namespace Core.Application.Features.ProviderDocuments.Commands.CreateDocument
{
    public class CreateDocumentCommandValidator : AbstractValidator<CreateDocumentCommand>
    {
        public CreateDocumentCommandValidator()
        {
            RuleFor(d => d.dto.Type)
                .IsInEnum().WithMessage("نوع المستند غير صالح.");

            RuleFor(d => d.dto.DocumentUrl)
                .NotEmpty().WithMessage("رابط المستند مطلوب.");

            RuleFor(d => d.ProviderId)
                .NotEmpty().WithMessage("معرّف المزوّد مطلوب.");
        }
    }
}
