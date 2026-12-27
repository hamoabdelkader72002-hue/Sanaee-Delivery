using SanaeeCustomer.Models;

namespace SanaeeCustomer.Services;

/// <summary>
/// حالة عرض العميل (الملف الشخصي). هوية المستخدم تأتي من AuthSession بعد تسجيل الدخول،
/// لا من إعدادات ثابتة ولا من مبدّل مستخدمين.
/// </summary>
public class CustomerSession
{
    private readonly AuthSession _auth;

    public CustomerSession(AuthSession auth)
    {
        _auth = auth;
    }

    public int UserId => _auth.UserId;
    public CustomerProfile? Profile { get; private set; }

    public event Action? Changed;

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