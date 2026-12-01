using MediatR;

namespace Core.Application.Features.Payments.Commands.ConfirmCashPayment
{
    /// <summary>تأكيد الفني استلام المبلغ النقدي باستخدام الرمز الذي يحمله العميل.</summary>
    public sealed record ConfirmCashPaymentCommand(int PaymentId, string Code) : IRequest;
}
