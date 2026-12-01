using FluentValidation;

namespace Core.Application.Features.Payments.Commands.CreatePayment
{
    public class CreatePaymentCommandValidator : AbstractValidator<CreatePaymentCommand>
    {
        public CreatePaymentCommandValidator()
        {
            // مبلغ دفعة الطلب يُحسب من الاتفاق المعتمد، لذلك لا نطلب من العميل إرساله.
            RuleFor(p => p.Amount)
                .GreaterThan(0).WithMessage("المبلغ يجب أن يكون أكبر من صفر.")
                .When(p => p.Type != Core.Domain.Enums.PaymentType.OrderPayment);

            RuleFor(p => p.Amount)
                .GreaterThanOrEqualTo(0).WithMessage("المبلغ لا يمكن أن يكون سالبًا.")
                .When(p => p.Type == Core.Domain.Enums.PaymentType.OrderPayment);

            RuleFor(p => p.Method)
                .IsInEnum().WithMessage("طريقة الدفع غير صالحة.");

            RuleFor(p => p.Type)
                .IsInEnum().WithMessage("النوع غير صالح.");

            RuleFor(p => p.UserId)
                .NotEmpty().WithMessage("معرّف المستخدم مطلوب.");

            RuleFor(p => p.OrderId)
                .NotNull().WithMessage("معرّف الطلب مطلوب لدفعات الطلبات.")
                .When(p => p.Type == Core.Domain.Enums.PaymentType.OrderPayment);

            RuleFor(p => p.OrderId)
                .Null().WithMessage("معرّف الطلب غير مسموح لهذا النوع من الدفعات.")
                .When(p => p.Type != Core.Domain.Enums.PaymentType.OrderPayment);

            RuleFor(p => p.IdempotencyKey)
                .MaximumLength(100).WithMessage("مفتاح Idempotency يجب ألا يتجاوز 100 حرف.");

            // شحن المحفظة يجب أن يحمل مفتاحًا حتى لا يُنشئ retry نفس الشحن مرتين.
            RuleFor(p => p.IdempotencyKey)
                .NotEmpty().WithMessage("مفتاح Idempotency مطلوب لعمليات شحن المحفظة.")
                .When(p => p.Type == Core.Domain.Enums.PaymentType.WalletTopUp);
        }
    }
}
