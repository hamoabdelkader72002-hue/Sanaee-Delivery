
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.ProviderDocuments.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.ProviderDocuments.Queries.GetAllProviderDocuments
{
    public sealed class GetAllProviderDocumentsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetAllProviderDocumentsQuery, IReadOnlyList<GetDocumentDto>>
    {
        public async Task<IReadOnlyList<GetDocumentDto>> Handle(GetAllProviderDocumentsQuery request, CancellationToken cts)
        {
            var documents = await unitOfWork.Repository<ProviderDocument>()
                                      .GetQueryableAsNoTracking()
                                      .IgnoreQueryFilters()   // تجاوز الفلتر العام (Status != Approved) لأننا نريد المقبولة فقط
                                      .AsNoTracking()
                                      .Where(d => d.ProviderId == request.ProviderId && d.Status == DocumentStatus.Approved)
                                      .ProjectTo<GetDocumentDto>(mapper.ConfigurationProvider)
                                      .ToListAsync(cts);

            if (documents.Count == 0)
                throw new NotFoundException(nameof(ProviderDocument), request.ProviderId);

            return documents;
        }
    }
}
