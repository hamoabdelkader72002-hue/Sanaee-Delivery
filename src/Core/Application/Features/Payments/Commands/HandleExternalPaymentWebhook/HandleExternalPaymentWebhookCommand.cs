using Core.Application.Common.Payments;
using MediatR;

namespace Core.Application.Features.Payments.Commands.HandleExternalPaymentWebhook
{
    public sealed record HandleExternalPaymentWebhookCommand(
        ExternalPaymentWebhookEvent Event) : IRequest;
}
