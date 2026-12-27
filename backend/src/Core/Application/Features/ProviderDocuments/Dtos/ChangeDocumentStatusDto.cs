using Core.Domain.Enums;

namespace Core.Application.Features.ProviderDocuments.Dtos
{
    public class ChangeDocumentStatusDto
    {
        public int DocumentId { get; set; }
        public DocumentStatus status { get; set; }
    }
}
