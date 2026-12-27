
using Core.Application.Features.ProviderDocuments.Dtos;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.ProviderDocuments.Commands.ChangeDocumentStatus
{
    public sealed record ChangeDocumentStatusCommand(ChangeDocumentStatusDto dto, int? AdminId = null) : IRequest;
    
    
}
