using FluentValidation;

namespace Core.Application.Features.Payments.Commands.ResolvePaymentComplaint
{
    public class ResolvePaymentComplaintCommandValidator : AbstractValidator<ResolvePaymentComplaintCommand>
    {
        public ResolvePaymentComplaintCommandValidator()
        {
            RuleFor(c => c.ComplaintId)
                .GreaterThan(0).WithMessage("معرّف الشكوى غير صالح.");

            RuleFor(c => c.AdminId)
                .GreaterThan(0).WithMessage("معرّف الإداري غير صالح.");

            RuleFor(c => c.Note)
                .MaximumLength(1000).WithMessage("ملاحظة الحل يجب ألا تتجاوز 1000 حرف.");
        }
    }
}