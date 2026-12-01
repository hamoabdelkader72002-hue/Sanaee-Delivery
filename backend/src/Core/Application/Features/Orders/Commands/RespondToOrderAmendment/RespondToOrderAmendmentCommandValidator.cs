using FluentValidation;

namespace Core.Application.Features.Orders.Commands.RespondToOrderAmendment
{
    public class RespondToOrderAmendmentCommandValidator : AbstractValidator<RespondToOrderAmendmentCommand>
    {
        public RespondToOrderAmendmentCommandValidator()
        {
            RuleFor(p => p.AmendmentId)
                .NotEmpty().WithMessage("رقم طلب التعديل مطلوب.");

            RuleFor(p => p.ResponderUserId)
                .NotEmpty().WithMessage("رقم المستخدم مطلوب.");

            RuleFor(p => p.Note)
                .MaximumLength(500).WithMessage("الملاحظات طويلة جداً.");
        }
    }
}
