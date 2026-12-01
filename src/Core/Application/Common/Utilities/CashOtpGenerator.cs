using System.Security.Cryptography;

namespace Core.Application.Common.Utilities
{
    /// <summary>توليد رمز تحقق نقدي مكوّن من 6 أرقام.</summary>
    public static class CashOtpGenerator
    {
        public static string Generate()
            => RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
    }
}
