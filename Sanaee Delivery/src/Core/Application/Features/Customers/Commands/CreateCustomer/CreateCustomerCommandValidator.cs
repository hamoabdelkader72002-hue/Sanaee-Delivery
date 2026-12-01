using FluentValidation;


namespace Core.Application.Features.Customers.Commands.CreateCustomer
{
    public class CreateCustomerCommandValidator : AbstractValidator<CreateCustomerCommand>
    {
        public CreateCustomerCommandValidator()
        {
            RuleFor(u => u.FirstName)
                .NotEmpty().WithMessage("الاسم الأول مطلوب.")
                .MaximumLength(50).WithMessage("الاسم الأول يجب ألا يتجاوز 50 حرفًا.");

            RuleFor(u => u.LastName)
                .NotEmpty().WithMessage("اسم العائلة مطلوب.")
                .MaximumLength(50).WithMessage("اسم العائلة يجب ألا يتجاوز 50 حرفًا.");

            RuleFor(u => u.Email)
                .NotEmpty().WithMessage("البريد الإلكتروني مطلوب.")
                .MaximumLength(150).WithMessage("البريد الإلكتروني يجب ألا يتجاوز 150 حرفًا.");

            RuleFor(u => u.Password)
                .NotEmpty().WithMessage("كلمة المرور مطلوبة.");

            RuleFor(u => u.PhoneNumber)
                .NotEmpty().WithMessage("رقم الهاتف مطلوب.")
                .Matches(@"^\+?[0-9]{8,15}$")
                .WithMessage("رقم الهاتف غير صالح. استخدم صيغة دولية أو محلية صحيحة.");

            RuleFor(u => u.OtpCode)
                .NotEmpty().WithMessage("رمز التحقق مطلوب.");


            When(u => u.Address is not null, () =>
            {

                RuleFor(a => a.Address!.Title)
                    .NotEmpty().WithMessage("العنوان مطلوب.")
                    .MaximumLength(100).WithMessage("العنوان يجب ألا يتجاوز 100 حرف.");

                RuleFor(a => a.Address!.City).NotEmpty().WithMessage("المدينة مطلوبة.");

                RuleFor(a => a.Address!.Region).NotEmpty().WithMessage("المنطقة مطلوبة.");

                RuleFor(a => a.Address!.Street).NotEmpty().WithMessage("الشارع مطلوب.");

                RuleFor(a => a.Address!.BuildingNumber).MaximumLength(20);

                RuleFor(a => a.Address!.ApartmentNumber).MaximumLength(20);

                RuleFor(a => a.Address!.Notes).MaximumLength(500);

            });
        }
    }
}