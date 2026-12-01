using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.ProviderDocuments.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.ProviderDocuments.Queries.GetNotApprovedDocuments
{
    public sealed class GetNotApprovedDocumentsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetNotApprovedDocumentsQuery, IReadOnlyList<GetDocumentDto>>
    {
        public async Task<IReadOnlyList<GetDocumentDto>> Handle(GetNotApprovedDocumentsQuery request, CancellationToken cts)
        {
            var documents = await unitOfWork.Repository<ProviderDocument>()
                                            .GetQueryableAsNoTracking()
                                            .IgnoreQueryFilters()
                                            .Where(d => d.ProviderId == request.ProviderId && d.Status != DocumentStatus.Approved)
                                            .ProjectTo<GetDocumentDto>(mapper.ConfigurationProvider)
                                            .ToListAsync(cts);

            return documents;
        }
    }
}
