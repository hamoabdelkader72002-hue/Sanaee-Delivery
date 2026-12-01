
using FluentValidation;

namespace Core.Application.Features.Orders.Queries.GetAllOrdersByCustomer
{
    public class GetAllOrdersByCustomerQueryValidator : AbstractValidator<GetAllOrdersByCustomerQuery>
    {
        public GetAllOrdersByCustomerQueryValidator()
        {
            RuleFor(o => o.CustomerId)
                .GreaterThan(0)
                .WithMessage("معرّف العميل مطلوب.");

            RuleFor(x => x.SearchTerm)
                .MaximumLength(200)
                .When(x => x.SearchTerm is not null)
                .WithMessage("نص البحث يجب ألا يتجاوز 200 حرف.");

            RuleFor(x => x.Status)
                .IsInEnum()
                .When(x => x.Status.HasValue)
                .WithMessage("حالة الطلب غير صالحة.");

            RuleFor(x => x.CategoryId)
                .GreaterThan(0)
                .When(x => x.CategoryId.HasValue)
                .WithMessage("معرّف التصنيف يجب أن يكون أكبر من صفر.");

            RuleFor(x => x)
                .Must(x => !x.FromDate.HasValue ||
                           !x.ToDate.HasValue ||
                           x.FromDate.Value.Date <= x.ToDate.Value.Date)
                .WithMessage("تاريخ البداية يجب أن يكون قبل تاريخ النهاية أو مساويًا له.");
        }
    }
}
