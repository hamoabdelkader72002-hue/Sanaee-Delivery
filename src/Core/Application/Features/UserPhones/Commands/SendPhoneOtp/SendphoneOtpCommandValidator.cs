

using FluentValidation;

namespace Core.Application.Features.UserPhones.Commands.SendPhoneOtp
{
    public class SendphoneOtpCommandValidator : AbstractValidator<SendphoneOtpCommand>
    {
        public SendphoneOtpCommandValidator()
        {
            RuleFor(up => up.PhoneNumber)
                .NotEmpty().WithMessage("رقم الهاتف مطلوب.")
                .Matches(@"^\+?[0-9]{8,15}$")
                .WithMessage("رقم الهاتف غير صالح. استخدم صيغة دولية أو محلية صحيحة.");

            RuleFor(up => up.Purpose)
                .IsInEnum().WithMessage("غرض رمز التحقق غير صالح.");
        }
    }
}
