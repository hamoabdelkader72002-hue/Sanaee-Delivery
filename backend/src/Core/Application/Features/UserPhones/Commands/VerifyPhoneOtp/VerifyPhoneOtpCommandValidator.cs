

using FluentValidation;

namespace Core.Application.Features.UserPhones.Commands.VerifyPhoneOtp
{
    public class VerifyPhoneOtpCommandValidator : AbstractValidator<VerifyPhoneOtpCommand>
    {
        public VerifyPhoneOtpCommandValidator()
        {
            RuleFor(up => up.UserId)
                .NotEmpty().WithMessage("معرّف المستخدم مطلوب.");

            RuleFor(up => up.PhoneNumber)
                .NotEmpty().WithMessage("رقم الهاتف مطلوب.")
                .Matches(@"^\+?[0-9]{8,15}$")
                .WithMessage("رقم الهاتف غير صالح. استخدم صيغة دولية أو محلية صحيحة.");

            RuleFor(up => up.Code)
                .NotEmpty().WithMessage("الرمز مطلوب.");
        }
    }
}
