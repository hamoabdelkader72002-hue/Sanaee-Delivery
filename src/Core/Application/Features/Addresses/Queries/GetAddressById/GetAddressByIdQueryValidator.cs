using FluentValidation;

namespace Core.Application.Features.Addresses.Queries.GetAddressById
{
    public class GetAddressByIdQueryValidator : AbstractValidator<GetAddressByIdQuery>
    {
        public GetAddressByIdQueryValidator()
        {
            RuleFor(p => p.AddressId)
                .GreaterThan(0).WithMessage("معرّف العنوان يجب أن يكون أكبر من صفر.");
        }
    }
}
