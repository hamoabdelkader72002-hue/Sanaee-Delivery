using Core.Application.Common.Models;
using MediatR;

namespace Core.Application.Features.UserPhones.Commands.SendPhoneOtp
{
    /// <summary>
    /// طلب إرسال رمز تحقق. الغرض الافتراضي هو التسجيل للحفاظ على
    /// توافق العملاء الحاليين، ويمكن تمرير PhoneVerification عند تغيير رقم الهاتف.
    /// </summary>
    public sealed record SendphoneOtpCommand(
        string PhoneNumber,
        OtpPurpose Purpose = OtpPurpose.Registration) : IRequest<string>;
}
