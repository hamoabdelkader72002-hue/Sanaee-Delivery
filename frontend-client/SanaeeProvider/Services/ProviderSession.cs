using SanaeeProvider.Models;

namespace SanaeeProvider.Services;

/// <summary>
/// حالة عرض المزوّد (الملف الشخصي). الهوية (UserId و ProviderId) تأتي من AuthSession
/// بعد تسجيل الدخول، لا من إعدادات ثابتة ولا من مبدّل مزوّدين.
/// </summary>
public class ProviderSession
{
    private readonly AuthSession _auth;

    public ProviderSession(AuthSession auth)
    {
        _auth = auth;
    }

    public int ProviderId => _auth.ProviderId ?? 0;
    public int UserId => _auth.UserId;
    public ProviderProfile? Profile { get; private set; }

    public event Action? Changed;

    public void SetProfile(ProviderProfile profile)
    {
        var changed = Profile is null ||
                      Profile.ProviderId != profile.ProviderId ||
                      Profile.FullName != profile.FullName ||
                      Profile.IsProviderAvailable != profile.IsProviderAvailable;

        Profile = profile;

        if (changed)
            Changed?.Invoke();
    }
}