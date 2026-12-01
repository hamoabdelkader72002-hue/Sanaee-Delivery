using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Payments.Commands.CreatePayment
{
    public sealed record CreatePaymentCommand
        (
            decimal Amount,
            PaymentMethod Method,
            PaymentType Type,
            int UserId,
            int? OrderId,
            string? IdempotencyKey = null

        ) : IRequest<int>;
    
}
