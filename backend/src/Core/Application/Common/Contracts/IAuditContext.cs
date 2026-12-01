using Core.Domain.Enums;

namespace Core.Application.Common.Contracts
{
    /// <summary>
    /// سياق موحّد للفاعل ومعلومات الطلب الحالي (IP/User-Agent).
    /// يُسجّل Scoped في الـ API ويُستخدم في كل العمليات الحساسة.
    /// </summary>
    public interface IAuditContext
    {
        int? ActorId { get; }
        UserType? ActorRole { get; }
        string? IpAddress { get; }
        string? UserAgent { get; }
    }
}
