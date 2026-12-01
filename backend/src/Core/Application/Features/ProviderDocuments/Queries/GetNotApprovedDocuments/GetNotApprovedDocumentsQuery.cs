using Core.Application.Features.ProviderDocuments.Dtos;
using MediatR;

namespace Core.Application.Features.ProviderDocuments.Queries.GetNotApprovedDocuments
{
    public sealed record GetNotApprovedDocumentsQuery(int ProviderId) : IRequest<IReadOnlyList<GetDocumentDto>>;
}
