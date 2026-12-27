using Application.Common.Contracts;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Application.Features.ProviderDocuments.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.ProviderDocuments.Queries.GetNotApprovedDocuments
{
    public sealed class GetNotApprovedDocumentsQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser) : IRequestHandler<GetNotApprovedDocumentsQuery, IReadOnlyList<GetDocumentDto>>
    {
        public async Task<IReadOnlyList<GetDocumentDto>> Handle(GetNotApprovedDocumentsQuery request, CancellationToken cts)
        {
            if (!currentUser.IsInRole(nameof(UserType.Admin)))
            {
                var providerId = await OwnershipGuard.ResolveProviderIdAsync(unitOfWork, currentUser, cts);
                if (request.ProviderId != providerId)
                    throw new NotFoundException(nameof(ProviderDocument), request.ProviderId);
            }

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
