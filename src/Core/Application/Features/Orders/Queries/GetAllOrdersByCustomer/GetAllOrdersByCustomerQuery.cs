

using Core.Application.Features.Orders.Dtos;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Orders.Queries.GetAllOrdersByCustomer
{
    /// <summary>
    /// طلبات عميل واحد. بدون فلتر حالة تُستبعد الطلبات المكتملة والملغاة،
    /// ويمكن طلب حالة محددة صراحةً لعرض السجل الكامل. ToDate يُضمّن اليوم كاملًا.
    /// </summary>
    public sealed record GetAllOrdersByCustomerQuery(
        int CustomerId,
        string? SearchTerm = null,
        OrderStatus? Status = null,
        int? CategoryId = null,
        DateTime? FromDate = null,
        DateTime? ToDate = null
    ) : IRequest<IReadOnlyList<GetAllOrdersForCustomerDto>>;
}
