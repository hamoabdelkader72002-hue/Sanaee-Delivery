using Core.Application.Common.Contracts.Security;
using Microsoft.Extensions.Options;
using Persistence.Security;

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
        new Persistence.Security.PasswordHasher();
}
