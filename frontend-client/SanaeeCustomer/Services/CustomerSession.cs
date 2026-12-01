using SanaeeCustomer.Models;

namespace SanaeeCustomer.Services;

/// <summary>
/// جلسة العميل الحالية. في هذه النسخة التجريبية يتم تحديد العميل من الإعدادات
/// أو من نافذة تبديل العميل، إلى أن تُضاف المصادقة لاحقًا.
/// </summary>
public class CustomerSession
{
    public CustomerSession(IConfiguration configuration)
    {
        UserId = configuration.GetValue("Customer:UserId", 2);
    }

    public int UserId { get; private set; }
    public CustomerProfile? Profile { get; private set; }

    public event Action? Changed;

    public void SetUser(int userId)
    {
        if (userId <= 0 || userId == UserId) return;
        UserId = userId;
        Profile = null;
        Changed?.Invoke();
    }

    public void SetProfile(CustomerProfile profile)
    {
        var changed = Profile is null ||
                      Profile.UserId != profile.UserId ||
                      Profile.FullName != profile.FullName ||
                      Profile.Email != profile.Email;

        Profile = profile;

        if (changed)
            Changed?.Invoke();
    }
}