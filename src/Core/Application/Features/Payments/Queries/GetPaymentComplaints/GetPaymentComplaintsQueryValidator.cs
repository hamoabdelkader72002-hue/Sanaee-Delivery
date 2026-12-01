using FluentValidation;

namespace Core.Application.Features.Payments.Queries.GetPaymentComplaints
{
    public class GetPaymentComplaintsQueryValidator : AbstractValidator<GetPaymentComplaintsQuery>
    {
        public GetPaymentComplaintsQueryValidator()
        {
            RuleFor(q => q.PageNumber)
                .GreaterThan(0).WithMessage("رقم الصفحة يجب أن يكون أكبر من صفر.");

            RuleFor(q => q.PageSize)
                .InclusiveBetween(1, 100).WithMessage("حجم الصفحة يجب أن يكون بين 1 و100.");
        }
    }
}