using Application.Common.Contracts;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Orders.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Orders.Queries.GetOrderById
{
    public sealed class GetOrderByIdQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser) : IRequestHandler<GetOrderByIdQuery, GetOrderDto>
    {
        public async Task<GetOrderDto> Handle(GetOrderByIdQuery request, CancellationToken cts)
        {
            var userId = currentUser.GetRequiredUserId();
            var isAdmin = currentUser.IsInRole(nameof(UserType.Admin));


            var query = unitOfWork.Repository<Order>()
                                  .GetQueryableAsNoTracking()
                                  .Where(o => o.Id == request.OrderId);

            var isProvider = currentUser.IsInRole(nameof(UserType.Provider));

            if(!isAdmin)
            {
                query = query.Where(o =>
                    o.UserId == userId ||                                   // العميل صاحب الطلب
                    o.Offers.Any(of => of.Provider.UserId == userId) ||     // مزوّد قدّم عرضًا
                    (o.Offer != null && o.Offer.Provider.UserId == userId) || // المزوّد المقبول
                    (isProvider && o.Status == OrderStatus.Pending)          // مزوّد يستعرض طلبًا مفتوحًا
                );
            }

            var order = await query
            .ProjectTo<GetOrderDto>(mapper.ConfigurationProvider)
            .FirstOrDefaultAsync(cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), request.OrderId);

            return order;
        }
    }
}
