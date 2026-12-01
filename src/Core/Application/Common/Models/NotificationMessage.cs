namespace Core.Application.Common.Models
{
    /// <summary>
    /// رسالة إشعار جاهزة للإرسال إلى مستخدم عبر القناة المُهيّأة.
    /// </summary>
    public sealed record NotificationMessage(int UserId, string Title, string Message);
}
