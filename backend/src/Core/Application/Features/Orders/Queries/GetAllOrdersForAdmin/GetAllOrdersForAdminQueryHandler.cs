
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Security;
using Core.Application.Features.Orders.Dtos;
using Core.Application.Common.Extentions;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Models;
using Microsoft.EntityFrameworkCore;
using Core.Domain.Entities;
using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Application.Common.Contracts;
using Core.Domain.Enums;
using Core.Application.Common.Exceptions;

namespace Core.Application.Features.Orders.Queries.GetAllOrdersForAdmin
{
    public sealed class GetAllOrdersForAdminQueryHandler(IUnitOfWork unitOfWork, IMapper mapper, IBlindIndexService blindIndexer, ICurrentUserService currentUser) : IRequestHandler<GetAllOrdersForAdminQuery, PagedResult<GetAllOrdersDto>>
    {
        public async Task<PagedResult<GetAllOrdersDto>> Handle(GetAllOrdersForAdminQuery request, CancellationToken cts)
        {

            if (!currentUser.IsInRole(nameof(UserType.Admin)))
                throw new ForbiddenAccessException("لا تملك صلاحية الوصول لهذا العنصر.");

            // شاشة الإدارة يجب أن ترى الطلبات حتى لو كان العميل أو التصنيف
            // أو العنوان محذوفًا حذفًا ناعمًا، مع إظهار حالة الحذف في الـ DTO.
            var query = unitOfWork.Repository<Order>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()
                .AsNoTracking();

            // 1. البحث: رقم الطلب، اسم/هاتف العميل، اسم المزوّد، التصنيف، ووصف المشكلة.
            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var search = request.SearchTerm.Trim();
                var searchHash = blindIndexer.Compute(search);
                var orderId = int.TryParse(search, out var parsedOrderId)
                    ? parsedOrderId
                    : (int?)null;

                query = orderId.HasValue
                    ? query.Where(order =>
                        order.Id == orderId.Value ||
                        order.User.FirstName.Contains(search) ||
                        order.User.LastName.Contains(search) ||
                        (order.User.FirstName + " " + order.User.LastName).Contains(search) ||
                        order.User.Email.Contains(search) ||
                        order.User.Phones.Any(phone => phone.PhoneNumberHash == searchHash || phone.PhoneNumberLast4.Contains(search)) ||
                        order.Category.Name.Contains(search) ||
                        order.ProblemDescription.Contains(search) ||
                        (order.Offer != null && (
                            order.Offer.Provider.User.FirstName.Contains(search) ||
                            order.Offer.Provider.User.LastName.Contains(search) ||
                            (order.Offer.Provider.User.FirstName + " " + order.Offer.Provider.User.LastName).Contains(search))))
                    : query.Where(order =>
                        order.User.FirstName.Contains(search) ||
                        order.User.LastName.Contains(search) ||
                        (order.User.FirstName + " " + order.User.LastName).Contains(search) ||
                        order.User.Email.Contains(search) ||
                        order.User.Phones.Any(phone => phone.PhoneNumberHash == searchHash || phone.PhoneNumberLast4.Contains(search)) ||
                        order.Category.Name.Contains(search) ||
                        order.ProblemDescription.Contains(search) ||
                        (order.Offer != null && (
                            order.Offer.Provider.User.FirstName.Contains(search) ||
                            order.Offer.Provider.User.LastName.Contains(search) ||
                            (order.Offer.Provider.User.FirstName + " " + order.Offer.Provider.User.LastName).Contains(search))));
            }

            // 2. فلتر الحالة.
            if (request.Status.HasValue)
            {
                query = query.Where(order => order.Status == request.Status.Value);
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

            var pagedResult = await query
                .OrderByDescending(order => order.Id)
                .ProjectTo<GetAllOrdersDto>(mapper.ConfigurationProvider)
                .ToPagedListAsync(request.PageNumber, request.PageSize, cts);

            return pagedResult;
        }
    }
}
