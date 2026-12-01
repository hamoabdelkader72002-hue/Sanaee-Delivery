using FluentValidation;

namespace Core.Application.Features.ProviderDocuments.Commands.ReUploadDocument
{
    public class ReUploadDocumentCommandValidator : AbstractValidator<ReUploadDocumentCommand>
    {
        public ReUploadDocumentCommandValidator()
        {
            RuleFor(d => d.DocumentId)
                .GreaterThan(0).WithMessage("معرّف المستند مطلوب.");

            RuleFor(d => d.ProviderId)
                .GreaterThan(0).WithMessage("معرّف المزوّد مطلوب.");

            RuleFor(d => d.DocumentUrl)
                .NotEmpty().WithMessage("رابط المستند مطلوب.")
                .MaximumLength(500).WithMessage("رابط المستند يجب ألا يتجاوز 500 حرف.");

            RuleFor(d => d.ActorId)
                .GreaterThan(0)
                .When(d => d.ActorId.HasValue)
                .WithMessage("معرّف المنفّذ يجب أن يكون أكبر من صفر.");
        }
    }
}
