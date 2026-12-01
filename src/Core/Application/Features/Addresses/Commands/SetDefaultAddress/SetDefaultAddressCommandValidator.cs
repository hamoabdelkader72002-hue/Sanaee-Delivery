

using FluentValidation;

namespace Core.Application.Features.Addresses.Commands.SetDefaultAddress
{
    public class SetDefaultAddressCommandValidator : AbstractValidator<SetDefaultAddressCommand>
    {
        public SetDefaultAddressCommandValidator()
        {
            RuleFor(p => p.AddressId)
                .GreaterThan(0).WithMessage("معرّف العنوان يجب أن يكون أكبر من صفر.");


            RuleFor(p => p.UserId)
                .GreaterThan(0).WithMessage("معرّف المستخدم يجب أن يكون أكبر من صفر.");
        }
    }
}
