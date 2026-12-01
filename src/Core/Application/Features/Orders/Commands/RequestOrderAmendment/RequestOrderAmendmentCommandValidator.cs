using FluentValidation;

namespace Core.Application.Features.Orders.Commands.RequestOrderAmendment
{
    public class RequestOrderAmendmentCommandValidator : AbstractValidator<RequestOrderAmendmentCommand>
    {
        public RequestOrderAmendmentCommandValidator()
        {
            RuleFor(p => p.OrderId)
                .NotEmpty().WithMessage("رقم الطلب مطلوب.");

            RuleFor(p => p.LaborCost)
                .GreaterThanOrEqualTo(0).WithMessage("تكلفة العمل لا يمكن أن تكون سالبة.");

            RuleFor(p => p.MaterialCost)
                .GreaterThanOrEqualTo(0).When(p => p.MaterialCost.HasValue)
                .WithMessage("تكلفة المواد لا يمكن أن تكون سالبة.");

            RuleFor(p => p)
                .Must(p => p.LaborCost + (p.MaterialCost ?? 0) > 0)
                .WithMessage("قيمة الاتفاق الجديدة يجب أن تكون أكبر من صفر.");

            RuleFor(p => p.Reason)
                .NotEmpty().WithMessage("سبب التعديل مطلوب.")
                .MinimumLength(5).WithMessage("يرجى كتابة سبب واضح للتعديل.")
                .MaximumLength(500).WithMessage("سبب التعديل طويل جداً.");

            RuleFor(p => p.RequestedByUserId)
                .NotEmpty().WithMessage("رقم مقدّم الطلب مطلوب.");

            RuleFor(p => p.RequestedByRole)
                .IsInEnum().WithMessage("جهة طلب التعديل غير صحيحة.");
        }
    }
}
