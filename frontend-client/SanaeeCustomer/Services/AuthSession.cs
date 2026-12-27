namespace SanaeeCustomer.Services;

/// <summary>
/// جلسة المصادقة على الخادم (Scoped لكل Circuit في Blazor Server).
/// تحتفظ بـ Access + Refresh في الذاكرة فقط — لا localStorage ولا كوكي متصفح.
/// </summary>
public sealed class AuthSession
{
    public string? AccessToken { get; private set; }
    public string? RefreshToken { get; private set; }
    public DateTime AccessTokenExpiresAtUtc { get; private set; }
    public DateTime RefreshTokenExpiresAtUtc { get; private set; }
    public int UserId { get; private set; }
    public string? Role { get; private set; }
    public string? FullName { get; private set; }
    public int? ProviderId { get; private set; }

    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(AccessToken);

    public bool IsAccessTokenExpired =>
        !IsAuthenticated || AsUtc(AccessTokenExpiresAtUtc) <= DateTime.UtcNow.AddSeconds(-30);

    public bool IsRefreshTokenExpired =>
        string.IsNullOrWhiteSpace(RefreshToken) || AsUtc(RefreshTokenExpiresAtUtc) <= DateTime.UtcNow;

    /// <summary>يُطلق عند تغيّر حالة الجلسة (دخول/خروج/انتهاء).</summary>
    public event Action? Changed;

    public void Set(AuthResultDto result)
    {
        AccessToken = result.AccessToken;
        RefreshToken = result.RefreshToken;
        AccessTokenExpiresAtUtc = result.AccessTokenExpiresAtUtc;
        RefreshTokenExpiresAtUtc = result.RefreshTokenExpiresAtUtc;
        UserId = result.UserId;
        Role = result.UserType;
        FullName = result.FullName;
        ProviderId = JwtPayload.GetInt(result.AccessToken, "provider_id");

        Changed?.Invoke();
    }

    public void Clear()
    {
        AccessToken = null;
        RefreshToken = null;
        AccessTokenExpiresAtUtc = default;
        RefreshTokenExpiresAtUtc = default;
        UserId = 0;
        Role = null;
        FullName = null;
        ProviderId = null;

        Changed?.Invoke();
    }

    /// <summary>مسح الجلسة عند فشل التجديد (انتهاء Refresh).</summary>
    public void Expire() => Clear();

    private static DateTime AsUtc(DateTime value)
        => value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();
}