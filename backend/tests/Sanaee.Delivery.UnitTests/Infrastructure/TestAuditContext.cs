using Core.Application.Common.Contracts;
using Core.Domain.Enums;

namespace Sanaee.Delivery.UnitTests.Infrastructure;

/// <summary>سياق تدقيق اختباري ثابت لاختبار كتابة IP وUser-Agent في سجلات التدقيق.</summary>
internal sealed class TestAuditContext : IAuditContext
{
    public int? ActorId { get; set; }
    public UserType? ActorRole { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}
