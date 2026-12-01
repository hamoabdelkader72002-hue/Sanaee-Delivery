using FluentValidation;

namespace Core.Application.Features.Addresses.Queries.GetDefaultAddress
{
    public class GetDefaultAddressQueryValidator : AbstractValidator<GetDefaultAddressQuery>
    {
        public GetDefaultAddressQueryValidator()
        {
            RuleFor(p => p.UserId)
                .GreaterThan(0).WithMessage("معرّف المستخدم يجب أن يكون أكبر من صفر.");
        }
    }
}
