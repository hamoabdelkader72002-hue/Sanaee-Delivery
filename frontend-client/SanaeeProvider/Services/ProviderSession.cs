using SanaeeProvider.Models;

namespace SanaeeProvider.Services;

/// <summary>
/// جلسة المزوّد الحالية. في هذه النسخة التجريبية يتم تحديد المزوّد من الإعدادات
/// أو من نافذة تبديل المزوّد، إلى أن تُضاف المصادقة لاحقًا.
/// </summary>
public class ProviderSession
{
    public ProviderSession(IConfiguration configuration)
    {
        ProviderId = configuration.GetValue("Provider:ProviderId", 1);
        UserId = configuration.GetValue("Provider:UserId", 3);
    }

    public int ProviderId { get; private set; }
    public int UserId { get; private set; }
    public ProviderProfile? Profile { get; private set; }

    public event Action? Changed;

    public void SetProvider(int providerId)
    {
        if (providerId <= 0 || providerId == ProviderId) return;
        ProviderId = providerId;
        Profile = null;
        Changed?.Invoke();
    }

    public void SetProfile(ProviderProfile profile)
    {
        var changed = Profile is null ||
                      Profile.ProviderId != profile.ProviderId ||
                      Profile.FullName != profile.FullName ||
                      Profile.IsProviderAvailable != profile.IsProviderAvailable;

        if (profile.ProviderId > 0) ProviderId = profile.ProviderId;
        if (profile.UserId > 0) UserId = profile.UserId;
        Profile = profile;

        if (changed)
            Changed?.Invoke();
    }
}