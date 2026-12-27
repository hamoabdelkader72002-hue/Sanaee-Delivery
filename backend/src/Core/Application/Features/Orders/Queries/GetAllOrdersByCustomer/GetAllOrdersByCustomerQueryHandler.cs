

using Application.Common.Contracts;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.Orders.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Orders.Queries.GetAllOrdersByCustomer
{
    public sealed class GetAllOrdersByCustomerQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser
    ) : IRequestHandler<GetAllOrdersByCustomerQuery, IReadOnlyList<GetAllOrdersForCustomerDto>>
    {
        public async Task<IReadOnlyList<GetAllOrdersForCustomerDto>> Handle(GetAllOrdersByCustomerQuery request, CancellationToken cts)
        {
            var userId = currentUser.GetRequiredUserId();
            var isAdmin = currentUser.IsInRole(nameof(UserType.Admin));

            var customerId = isAdmin ? request.CustomerId : userId;   // للعميل: نفسه دائمًا

            var query = unitOfWork.Repository<Order>()
                .GetQueryableAsNoTracking()
                .Where(order => order.UserId == customerId);

            // 1. الحالة: افتراضيًا نستبعد المكتمل والملغى، وعند اختيار حالة
            // محددة نعرضها (بما فيها المكتمل أو الملغى) لعرض السجل الكامل.
            if (request.Status.HasValue)
            {
                query = query.Where(order => order.Status == request.Status.Value);
            }
            else
            {
                query = query.Where(order =>
                    order.Status != OrderStatus.Cancelled &&
                    order.Status != OrderStatus.Completed);
            }

            // 2. البحث: رقم الطلب، التصنيف، ووصف المشكلة، واسم المزوّد.
            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var search = request.SearchTerm.Trim();
                var orderId = int.TryParse(search, out var parsedOrderId)
                    ? parsedOrderId
                    : (int?)null;

                query = orderId.HasValue
                    ? query.Where(order =>
                        order.Id == orderId.Value ||
                        order.Category.Name.Contains(search) ||
                        order.ProblemDescription.Contains(search) ||
                        (order.Offer != null && (
                            order.Offer.Provider.User.FirstName.Contains(search) ||
                            order.Offer.Provider.User.LastName.Contains(search) ||
                            (order.Offer.Provider.User.FirstName + " " + order.Offer.Provider.User.LastName).Contains(search))))
                    : query.Where(order =>
                        order.Category.Name.Contains(search) ||
                        order.ProblemDescription.Contains(search) ||
                        (order.Offer != null && (
                            order.Offer.Provider.User.FirstName.Contains(search) ||
                            order.Offer.Provider.User.LastName.Contains(search) ||
                            (order.Offer.Provider.User.FirstName + " " + order.Offer.Provider.User.LastName).Contains(search))));
            }

            // 3. فلتر التصنيف.
            if (request.CategoryId.HasValue)
            {
                query = query.Where(order => order.CategoryId == request.CategoryId.Value);
            }

            // 4. فلتر التاريخ. ToDate يُضمّن اليوم كاملًا.
            if (request.FromDate.HasValue)
            {
                query = query.Where(order => order.CreatedAt >= request.FromDate.Value);
            }

            if (request.ToDate.HasValue)
            {
                var exclusiveEnd = request.ToDate.Value.Date.AddDays(1);
                query = query.Where(order => order.CreatedAt < exclusiveEnd);
            }

            var orders = await query
                .OrderByDescending(order => order.CreatedAt)
                .ThenByDescending(order => order.Id)
                .ProjectTo<GetAllOrdersForCustomerDto>(mapper.ConfigurationProvider)
                .ToListAsync(cts);

            return orders;
        }
    }
}
