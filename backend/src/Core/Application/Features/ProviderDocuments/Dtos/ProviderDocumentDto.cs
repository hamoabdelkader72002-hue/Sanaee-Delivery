

using Core.Domain.Enums;

namespace Core.Application.Features.ProviderDocuments.Dtos
{
    public class ProviderDocumentDto
    {
        public DocumentType Type { get; set; }
        public string DocumentUrl { get; set; } = string.Empty;

        /// <summary>يُملأ فقط لتصريح العمل المرتبط بتصنيف معيّن.</summary>
        public int? CategoryId { get; set; }
    }
}
