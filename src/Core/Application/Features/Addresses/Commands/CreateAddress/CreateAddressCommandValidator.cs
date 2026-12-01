

using FluentValidation;

namespace Core.Application.Features.Addresses.Commands.CreateAddress
{
    public class CreateAddressCommandValidator : AbstractValidator<CreateAddressCommand>
    {
        public CreateAddressCommandValidator()
        {
            RuleFor(p => p.Title)
                .NotEmpty().WithMessage("العنوان مطلوب.")
                .MaximumLength(100).WithMessage("العنوان يجب ألا يتجاوز 100 حرف.");

            RuleFor(a => a.City).NotEmpty().WithMessage("المدينة مطلوبة.");

            RuleFor(a => a.Region).NotEmpty().WithMessage("المنطقة مطلوبة.");

            RuleFor(a => a.Street).NotEmpty().WithMessage("الشارع مطلوب.");

            RuleFor(a => a.BuildingNumber).MaximumLength(20);

            RuleFor(a => a.ApartmentNumber).MaximumLength(20);

            RuleFor(a => a.Notes).MaximumLength(500);

            RuleFor(a => a.UserId).GreaterThan(0).WithMessage("معرّف المستخدم مطلوب.");
        }
    }
}
