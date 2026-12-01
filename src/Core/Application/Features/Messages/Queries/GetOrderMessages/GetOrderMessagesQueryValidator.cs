using FluentValidation;

namespace Core.Application.Features.Messages.Queries.GetOrderMessages
{
    public class GetOrderMessagesQueryValidator : AbstractValidator<GetOrderMessagesQuery>
    {
        public GetOrderMessagesQueryValidator()
        {
            RuleFor(m => m.OrderId)
                .NotEmpty().WithMessage("معرّف الطلب مطلوب.");

            RuleFor(m => m.PageNumber)
                .GreaterThanOrEqualTo(1).WithMessage("رقم الصفحة يجب أن يكون 1 على الأقل.");

            RuleFor(m => m.PageSize)
                .InclusiveBetween(1, 100).WithMessage("حجم الصفحة يجب أن يكون بين 1 و100.");
        }
    }
}
