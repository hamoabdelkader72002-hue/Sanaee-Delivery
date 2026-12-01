using MediatR;

namespace Core.Application.Features.Payments.Commands.DisputePayment
{
    /// <summary>اعتراض العميل على تحصيل نقدي قبل تأكيده.</summary>
    public sealed record DisputePaymentCommand(int PaymentId, int UserId, string Reason) : IRequest;
}
