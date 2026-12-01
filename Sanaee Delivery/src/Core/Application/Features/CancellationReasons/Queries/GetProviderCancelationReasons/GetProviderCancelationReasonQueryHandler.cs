using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.CancellationReasons.Dto;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.CancellationReasons.Queries.GetProviderCancelationReasons
{
    public sealed class GetProviderCancelationReasonQueryHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetProviderCancelationReasonQuery, IReadOnlyList<GetUserCancelationReasonDto>>
    {
        async Task<IReadOnlyList<GetUserCancelationReasonDto>> IRequestHandler<GetProviderCancelationReasonQuery, IReadOnlyList<GetUserCancelationReasonDto>>.Handle(GetProviderCancelationReasonQuery request, CancellationToken cts)
        {
            var result = await unitOfWork.Repository<CancelationReason>()
                                         .GetQueryableAsNoTracking()
                                         .Where(cr => cr.ApplicableTo == UserType.Provider && cr.IsActive)
                                         .ProjectTo<GetUserCancelationReasonDto>(mapper.ConfigurationProvider)
                                         .ToListAsync(cts);

            return result;
        }
    }
}
