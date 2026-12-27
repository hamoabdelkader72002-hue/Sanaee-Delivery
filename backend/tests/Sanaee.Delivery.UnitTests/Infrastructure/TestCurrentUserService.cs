using Application.Common.Contracts;

namespace Sanaee.Delivery.UnitTests.Infrastructure;

/// <summary>
/// نسخة اختبارية من ICurrentUserService للتحكم في هوية المستخدم الحالي داخل الاختبارات.
/// </summary>
internal sealed class TestCurrentUserService : ICurrentUserService
{
    public int UserIdValue { get; set; }
    public int? ProviderId { get; set; }
    public string? Role { get; set; }

    public string? UserId => UserIdValue > 0 ? UserIdValue.ToString() : null;
    public bool IsAuthenticated => UserIdValue > 0;

    public bool IsInRole(string role) =>
        string.Equals(Role, role, StringComparison.Ordinal);

    public int GetRequiredUserId() =>
        UserIdValue > 0
            ? UserIdValue
            : throw new InvalidOperationException("Test user is not authenticated.");
}