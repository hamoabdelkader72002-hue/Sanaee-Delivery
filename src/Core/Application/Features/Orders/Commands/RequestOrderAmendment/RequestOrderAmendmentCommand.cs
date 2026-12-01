using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Orders.Commands.RequestOrderAmendment
{
    /// <summary>طلب تعديل قيمة الاتفاق من أحد الطرفين (يتطلب موافقة الطرف الآخر).</summary>
    public sealed record RequestOrderAmendmentCommand(
        int OrderId,
        decimal LaborCost,
        decimal? MaterialCost,
        string Reason,
        string? Photos,
        int RequestedByUserId,
        AmendmentRequesterRole RequestedByRole) : IRequest<int>;
}
