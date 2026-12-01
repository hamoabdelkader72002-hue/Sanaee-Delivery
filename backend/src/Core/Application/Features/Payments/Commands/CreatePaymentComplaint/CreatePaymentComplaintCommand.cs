using MediatR;

namespace Core.Application.Features.Payments.Commands.CreatePaymentComplaint
{
    /// <summary>
    /// فتح شكوى إدارية على دفعة نقدية بعد تأكيد التحصيل.
    /// لا تُغيّر حالة الدفع ولا تُحرّك أي رصيد.
    /// </summary>
    public sealed record CreatePaymentComplaintCommand(
        int PaymentId,
        int UserId,
        string Reason) : IRequest<int>;
}