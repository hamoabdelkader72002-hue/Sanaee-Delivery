

using FluentValidation;

namespace Core.Application.Features.Addresses.Commands.DeleteAddress
{
    public class DeleteAddressCommandValidator : AbstractValidator<DeleteAddressCommand>
    {
        public DeleteAddressCommandValidator()
        {
            RuleFor(p => p.AddressId)
                .GreaterThan(0).WithMessage("معرّف العنوان يجب أن يكون أكبر من صفر.");
        }
    }
}
