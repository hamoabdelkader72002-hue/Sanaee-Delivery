using Core.Application.Common.Contracts;
using MediatR;

namespace Core.Application.Features.UserPhones.Commands.SendPhoneOtp
{
    public sealed class SendphoneOtpCommandHandler(IOtpService otpService)
        : IRequestHandler<SendphoneOtpCommand, string>
    {
        public async Task<string> Handle(SendphoneOtpCommand request, CancellationToken cts)
        {
            // الإرسال يتم فعليًا هنا؛ لو فشل مزوّد SMS سيُرمى استثناء
            // ولن نرجع رسالة نجاح وهمية للمستخدم.
            await otpService.SendAsync(request.PhoneNumber, request.Purpose, cts);

            return "تم إرسال رمز التحقق بنجاح.";
        }
    }
}
