using Core.Application.Features.Payments.Dtos;
using MediatR;

namespace Core.Application.Features.Payments.Commands.ReissueCashPaymentCode
{
    /// <summary>إعادة إصدار رمز التحقق النقدي (عند انتهاء صلاحيته أو فقدانه).</summary>
    public sealed record ReissueCashPaymentCodeCommand(int PaymentId, int UserId) : IRequest<CashPaymentCodeDto>;
}
