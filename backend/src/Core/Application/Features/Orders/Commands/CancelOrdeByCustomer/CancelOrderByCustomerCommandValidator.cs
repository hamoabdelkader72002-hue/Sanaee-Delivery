
using FluentValidation;

namespace Core.Application.Features.Orders.Commands.CancelOrderByCustomer
{
    public class CancelOrderByCustomerCommandValidator : AbstractValidator<CancelOrderByCustomerCommand>
    {
        public CancelOrderByCustomerCommandValidator()
        {
            RuleFor(o => o.OrderId)
                .NotEmpty().WithMessage("معرّف الطلب مطلوب.");

            RuleFor(o => o.ReasonId)
                .NotEmpty().WithMessage("معرّف السبب مطلوب.");
        }
    }
}
