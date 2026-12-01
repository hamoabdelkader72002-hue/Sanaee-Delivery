using MediatR;

namespace Core.Application.Features.ProviderDocuments.Commands.ReUploadDocument
{
    public sealed record ReUploadDocumentCommand(
        int DocumentId,
        int ProviderId,
        string DocumentUrl,
        int? ActorId = null) : IRequest<int>;
}
