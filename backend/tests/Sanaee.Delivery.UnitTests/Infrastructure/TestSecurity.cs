using Core.Application.Common.Contracts.Security;
using Microsoft.Extensions.Options;
using Infrastructure.Persistence.Security;

namespace Sanaee.Delivery.UnitTests.Infrastructure;

/// <summary>
/// خدمات الأمان الحقيقية (AES-GCM / HMAC / PBKDF2) بمفاتيح اختبار ثابتة،
/// حتى تختبر الوحدات نفس المنطق المستخدم في التطبيق.
/// </summary>
internal static class TestSecurity
{
    private const string MasterKey = "XTzQhXD8swxWPZAbMkHcGTD55kHDEZ71CvXtEIJRNuk=";
    private const string LookupKey = "IstRA69WK4kHsPYrFmfCNanBbxkPP7vw8im9g2Y/wVg=";

    private static EncryptionSettings Settings => new()
    {
        MasterKey = MasterKey,
        LookupKey = LookupKey
    };

    public static IEncryptionService Encryption() =>
        new AesGcmEncryptionService(Options.Create(Settings));

    public static IBlindIndexService BlindIndex() =>
        new HmacBlindIndexService(Options.Create(Settings));

    public static IPasswordHasher PasswordHasher() =>
        new PasswordHasher();

    // مفاتيح JWT اختبارية صالحة (Base64 لـ 32 بايت) — لا علاقة لها بمفاتيح التطوير/الإنتاج.
    public const string JwtKey1 = "MDEyMzQ1Njc4OWFiY2RlZjAxMjM0NTY3ODlhYmNkZWY=";
    public const string JwtKey2 = "ZmVkY2JhOTg3NjU0MzIxMGZlZGNiYTk4NzY1NDMyMTA=";
    public const string JwtIssuer = "Sanaee.Delivery.Tests";
    public const string JwtAudience = "Sanaee.Delivery.Tests.Clients";

    public static JwtSettings JwtSettings(string activeKeyId = "k2") => new()
    {
        Issuer = JwtIssuer,
        Audience = JwtAudience,
        ActiveKeyId = activeKeyId,
        AccessTokenMinutes = 15,
        RefreshTokenDays = 14,
        Keys = new List<JwtKey>
        {
            new() { Kid = "k1", Key = JwtKey1 },
            new() { Kid = "k2", Key = JwtKey2 }
        }
    };

    public static JwtTokenService TokenService(string activeKeyId = "k2") =>
        new(Options.Create(JwtSettings(activeKeyId)));
}
