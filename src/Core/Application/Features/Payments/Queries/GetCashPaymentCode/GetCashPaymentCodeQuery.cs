using Core.Application.Features.Payments.Dtos;
using MediatR;

namespace Core.Application.Features.Payments.Queries.GetCashPaymentCode
{
    public sealed record GetCashPaymentCodeQuery(int PaymentId, int UserId) : IRequest<CashPaymentCodeDto>;
}
