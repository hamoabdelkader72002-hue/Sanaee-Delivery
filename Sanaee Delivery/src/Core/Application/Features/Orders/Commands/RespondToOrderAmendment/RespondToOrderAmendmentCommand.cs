using MediatR;

namespace Core.Application.Features.Orders.Commands.RespondToOrderAmendment
{
    /// <summary>موافقة أو رفض طلب تعديل الاتفاق من الطرف الآخر.</summary>
    public sealed record RespondToOrderAmendmentCommand(
        int AmendmentId,
        int ResponderUserId,
        bool Approve,
        string? Note) : IRequest;
}
