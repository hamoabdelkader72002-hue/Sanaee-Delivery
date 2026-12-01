using Core.Application.Features.Payments.Dtos;
using MediatR;

namespace Core.Application.Features.Payments.Commands.CreateStripePaymentIntent
{
    public sealed record CreateStripePaymentIntentCommand(
        int PaymentId,
        int UserId) : IRequest<StripePaymentIntentDto>;
}
