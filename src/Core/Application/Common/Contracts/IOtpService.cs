using Core.Application.Common.Models;

namespace Core.Application.Common.Contracts
{
    /// <summary>
    /// إنشاء رمز تحقق وإرساله والتحقق منه. الرمز مرتبط بالهاتف والغرض،
    /// ولا يُحفظ في الذاكرة إلا بعد نجاح إرسال الـ SMS.
    /// </summary>
    public interface IOtpService
    {
        Task SendAsync(
            string phoneNumber,
            OtpPurpose purpose,
            CancellationToken cts);

        void Verify(
            string phoneNumber,
            string code,
            OtpPurpose purpose);

        void Consume(
            string phoneNumber,
            OtpPurpose purpose);
    }
}
