using MediatR;

namespace Core.Application.Features.Payments.Commands.ResolvePaymentDispute
{
    /// <summary>حسم نزاع التحصيل النقدي من لوحة التحكم.</summary>
    public sealed record ResolvePaymentDisputeCommand(
        int PaymentId,
        int AdminId,
        bool Approve,
        string? Note) : IRequest;
}
