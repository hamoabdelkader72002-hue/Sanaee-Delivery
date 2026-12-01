using Core.Application.Common.Models;

namespace Core.Application.Common.Contracts
{
    /// <summary>
    /// إرسال SMS متزامن حتى نعرف هل تم الإرسال فعلاً قبل إخبار المستخدم بالنجاح.
    /// </summary>
    public interface ISmsSender
    {
        Task<SmsSendResult> SendAsync(
            string phoneNumber,
            string message,
            CancellationToken cts);
    }
}
