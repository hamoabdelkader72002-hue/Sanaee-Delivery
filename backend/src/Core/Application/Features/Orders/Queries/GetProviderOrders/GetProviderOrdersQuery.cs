using AutoMapper;
using AutoMapper.QueryableExtensions;
using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Extentions;
using Core.Application.Common.Models;
using Core.Application.Features.Orders.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Orders.Queries.GetProviderOrders
{
    /// <summary>
    /// الطلبات المتاحة للمزوّد (Pending) + الطلبات التي فاز بعرضها (المقبولة وما بعدها).
    /// </summary>
    public sealed record GetProviderOrdersQuery(int PageNumber = 1, int PageSize = 100)
        : IRequest<PagedResult<GetAllOrdersDto>>;

    public sealed class GetProviderOrdersQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser) : IRequestHandler<GetProviderOrdersQuery, PagedResult<GetAllOrdersDto>>
    {
        public async Task<PagedResult<GetAllOrdersDto>> Handle(GetProviderOrdersQuery request, CancellationToken cts)
        {
            if (!currentUser.IsInRole(nameof(UserType.Provider)))
                throw new ForbiddenAccessException("هذا المسار متاح للمزوّدين فقط.");

            var userId = currentUser.GetRequiredUserId();

            var query = unitOfWork.Repository<Order>()
                .GetQueryableAsNoTracking()
                .Where(o => o.Status == OrderStatus.Pending ||
                            (o.Offer != null && o.Offer.Provider.UserId == userId));

            return await query
                .OrderByDescending(o => o.Id)
                .ProjectTo<GetAllOrdersDto>(mapper.ConfigurationProvider)
                .ToPagedListAsync(request.PageNumber, request.PageSize, cts);
        }
    }
}