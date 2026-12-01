

using Core.Application.Features.Orders.Commands.CancelOrderByProvider;
using FluentValidation;

namespace Application.Features.Orders.Commands.CancelOrderByProvider
{
    public class CancelOrderByProviderCommandValidator : AbstractValidator<CancelOrderByProviderCommand>
    {
        public CancelOrderByProviderCommandValidator()
        {
            RuleFor(o => o.OrderId)
                .NotEmpty().WithMessage("معرّف الطلب مطلوب.");

            RuleFor(o => o.ReasonId)
                .NotEmpty().WithMessage("معرّف السبب مطلوب.");
        }
    }
}
