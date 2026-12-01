namespace Core.Application.Common.Models
{
    /// <summary>
    /// الغرض الذي أُرسل من أجله رمز التحقق. ربط الرمز بالغرض يمنع
    /// استخدام رمز التسجيل في عملية أخرى مثل تغيير رقم الهاتف.
    /// </summary>
    public enum OtpPurpose
    {
        Registration = 1,
        PhoneVerification = 2
    }
}
