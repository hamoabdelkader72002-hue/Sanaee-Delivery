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

namespace Core.Application.Features.ProviderDocuments.Queries.GetDocumentById
{
    public sealed class GetDocumentByIdQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser) : IRequestHandler<GetDocumentByIdQuery, GetDocumentDto>
    {
        public async Task<GetDocumentDto> Handle(GetDocumentByIdQuery request, CancellationToken cts)
        {
            if (!currentUser.IsInRole(nameof(UserType.Admin)))
            {
                var providerId = await OwnershipGuard.ResolveProviderIdAsync(unitOfWork, currentUser, cts);

                var belongs = await unitOfWork.Repository<ProviderDocument>()
                    .GetQueryableAsNoTracking()
                    .AnyAsync(d => d.DocumentId == request.DocumentId && d.ProviderId == providerId, cts);

                if (!belongs)
                    throw new NotFoundException(nameof(ProviderDocument), request.DocumentId);
            }

            var document = await unitOfWork.Repository<ProviderDocument>()
                .GetQueryableAsNoTracking()
                .ProjectTo<GetDocumentDto>(mapper.ConfigurationProvider)
                .FirstOrDefaultAsync(d => d.DocumentId == request.DocumentId, cts);

            if (document is null)
                throw new NotFoundException(nameof(ProviderDocument), request.DocumentId);

            return document;
        }
    }
}