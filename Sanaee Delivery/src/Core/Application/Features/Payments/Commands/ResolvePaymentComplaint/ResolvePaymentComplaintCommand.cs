using MediatR;

namespace Core.Application.Features.Payments.Commands.ResolvePaymentComplaint
{
    /// <summary>إغلاق شكوى إدارية بدون أي أثر مالي.</summary>
    public sealed record ResolvePaymentComplaintCommand(
        int ComplaintId,
        int AdminId,
        string? Note) : IRequest;
}