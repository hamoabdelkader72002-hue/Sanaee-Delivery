

using AutoMapper;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Providers.Dtos;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Providers.Queries.GetProviderById
{
    public sealed class GetProviderByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetProviderByIdQuery, ProviderDto>
    {
        public async Task<ProviderDto> Handle(GetProviderByIdQuery request, CancellationToken cts)
        {
            // نحمّل User صراحةً لأن ProviderDto العام يعرض الاسم الأول والأخير،
            // وبدون Include ستظهر الحقول فارغة.
            var provider = await unitOfWork.Repository<Provider>()
                .GetQueryableAsNoTracking()
                .AsNoTracking()
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.ProviderId == request.ProviderId, cts);

            if (provider is null)
                throw new NotFoundException(nameof(Provider), request.ProviderId);

            return mapper.Map<ProviderDto>(provider);
        }
    }
}
