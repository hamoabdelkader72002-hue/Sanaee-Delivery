

using FluentValidation;

namespace Core.Application.Features.Orders.Commands.CancelOrderByAdmin
{
    public class CancelOrderByAdminCommandValidator : AbstractValidator<CancelOrderByAdminCommand>
    {
        public CancelOrderByAdminCommandValidator()
        {
            RuleFor(o => o.OrderId)
                .NotEmpty().WithMessage("معرّف الطلب مطلوب.");

            RuleFor(o => o.ReasonId)
                .NotEmpty().WithMessage("معرّف السبب مطلوب.");

            RuleFor(o => o.IssueRefund)
                .NotNull().WithMessage("تحديد استرداد المبلغ مطلوب.");
        }
    }
}
