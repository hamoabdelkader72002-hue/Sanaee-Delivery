
using Core.Application.Features.ApplicationHistories.Dtos;
using Core.Application.Features.ProviderCategories.Dtos;
using Core.Application.Features.ProviderDocuments.Dtos;
using FluentValidation;

namespace Core.Application.Features.Providers.Commands.CreateProvider
{
    public class CreateProviderCommandValidator : AbstractValidator<CreateProviderCommand>
    {
        public CreateProviderCommandValidator()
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


            RuleFor(p => p.NationalNumber)
                .NotEmpty().WithMessage("الرقم القومي مطلوب.")
                .Matches(@"^[0-9]{14}$").WithMessage("الرقم القومي يجب ألا يتجاوز 14 حرفًا.");

            RuleFor(p => p.ProviderDocuments)
                .NotEmpty().WithMessage("مستند المزوّد مطلوب.")
                .Must(documents => documents is null ||
                    documents.Select(document => document.Type).Distinct().Count() == documents.Count)
                .WithMessage("لا يمكن إرسال أكثر من مستند من نفس النوع.");

            RuleForEach(x => x.ProviderDocuments)
            .SetValidator(new ProviderDocumentDtoValidator());

            RuleFor(x => x.ProviderCategories)
                .NotEmpty().WithMessage("تصنيف المزوّد مطلوب.");

            RuleForEach(x => x.ProviderCategories)
                .SetValidator(new ProviderCategoryDtoValidator());

        }
    }

    public class ProviderDocumentDtoValidator : AbstractValidator<ProviderDocumentDto>
    {
        public ProviderDocumentDtoValidator()
        {
            RuleFor(x => x.Type)
                .NotEmpty().WithMessage("نوع المستند غير صالح.");


            RuleFor(x => x.DocumentUrl)
                .NotEmpty().WithMessage("رابط المستند غير صالح.");
        }
    }

    public class ProviderCategoryDtoValidator : AbstractValidator<ProviderCategoryDto>
    {
        public ProviderCategoryDtoValidator()
        {
            RuleFor(x => x.YearsOfExperience)
                .GreaterThan(0).WithMessage("سنوات الخبرة مطلوبة.");

            RuleFor(x => x.CategoryId)
                .GreaterThan(0).WithMessage("معرّف التصنيف مطلوب.");
        }
    }
}
