
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.CancellationReasons.Dto;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.CancellationReasons.Queries.GetAllCancelationReasonByAdmin
{
    public sealed class GetAllCancelationReasonByAdminQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetAllCancelationReasonByAdminQuery, IReadOnlyList<CancelationReason>>
    {
        public async Task<IReadOnlyList<CancelationReason>> Handle(GetAllCancelationReasonByAdminQuery request, CancellationToken cts)
        {
            var result = await unitOfWork.Repository<CancelationReason>()
                                         .GetQueryableAsNoTracking()
                                         .IgnoreQueryFilters()
                                         .ToListAsync(cts);

            return result;
        }
    }
}
