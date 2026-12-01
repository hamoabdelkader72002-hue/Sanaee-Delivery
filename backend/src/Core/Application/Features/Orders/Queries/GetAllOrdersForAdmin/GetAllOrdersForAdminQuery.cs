

using Core.Application.Features.Orders.Dtos;
using Core.Application.Common.Models;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Orders.Queries.GetAllOrdersForAdmin
{
    /// <summary>
    /// قائمة الطلبات للإدارة مع البحث والفلاتر والترقيم.
    /// البحث يغطي رقم الطلب، اسم العميل، هاتف العميل، اسم المزوّد،
    /// التصنيف، ووصف المشكلة. ToDate يُضمّن اليوم كاملًا.
    /// </summary>
    public sealed record GetAllOrdersForAdminQuery(

            int PageNumber = 1,
            int PageSize = 10,
            string? SearchTerm = null,
            OrderStatus? Status = null,
            int? CategoryId = null,
            DateTime? FromDate = null,
            DateTime? ToDate = null

        ) : IRequest<PagedResult<GetAllOrdersDto>>;

}
