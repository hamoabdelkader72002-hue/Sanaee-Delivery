using AutoMapper;
using AutoMapper.QueryableExtensions;
using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Application.Features.ProviderDocuments.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.ProviderDocuments.Queries.GetAllProviderDocuments
{
    public sealed class GetAllProviderDocumentsQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser) : IRequestHandler<GetAllProviderDocumentsQuery, IReadOnlyList<GetDocumentDto>>
    {
        public async Task<IReadOnlyList<GetDocumentDto>> Handle(GetAllProviderDocumentsQuery request, CancellationToken cts)
        {
            if (!currentUser.IsInRole(nameof(UserType.Admin)))
            {
                var providerId = await OwnershipGuard.ResolveProviderIdAsync(unitOfWork, currentUser, cts);

                if (request.ProviderId != providerId)
                    throw new NotFoundException(nameof(ProviderDocument), request.ProviderId);
            }

            var documents = await unitOfWork.Repository<ProviderDocument>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()   // نُظهر المستندات غير المعتمدة أيضًا لصاحبها/للأدمن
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