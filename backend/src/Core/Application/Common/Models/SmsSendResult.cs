namespace Core.Application.Common.Models
{
    /// <summary>نتيجة محاولة إرسال رسالة SMS.</summary>
    public sealed record SmsSendResult(bool IsSuccess, string? ErrorMessage = null);
}
