
using Core.Domain.Enums;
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
                .NotEmpty().WithMessage("رابط المستند مطلوب.")
                .MaximumLength(500).WithMessage("رابط المستند أطول من الحد المسموح.");

            RuleFor(d => d.ProviderId)
                .NotEmpty().WithMessage("معرّف المزوّد مطلوب.");

            RuleFor(d => d.dto.CategoryId)
                .Must((command, categoryId) =>
                    categoryId is null || command.dto.Type == DocumentType.WorkPermit)
                .WithMessage("ربط المستند بتصنيف متاح لتصريح العمل فقط.");
        }
    }
}
