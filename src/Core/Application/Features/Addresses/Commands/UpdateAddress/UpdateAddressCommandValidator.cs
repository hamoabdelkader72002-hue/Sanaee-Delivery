

using FluentValidation;

namespace Core.Application.Features.Addresses.Commands.UpdateAddress
{
    public class UpdateAddressCommandValidator : AbstractValidator<UpdateAddressCommand>
    {
        public UpdateAddressCommandValidator()
        {
            RuleFor(p => p.AddressId)
                .GreaterThan(0).WithMessage("معرّف العنوان يجب أن يكون أكبر من صفر.");

            RuleFor(a => a.address.Title)
                .MaximumLength(100).WithMessage("العنوان يجب ألا يتجاوز 100 حرف.");

            RuleFor(a => a.address.BuildingNumber)
                .MaximumLength(20);

            RuleFor(a => a.address.ApartmentNumber)
                .MaximumLength(20);

            RuleFor(a => a.address.Notes)
                .MaximumLength(500);
        }
    }
}
