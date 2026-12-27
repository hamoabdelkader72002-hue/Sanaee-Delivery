using Core.Application.Common.Contracts.Security;
using System.Globalization;
using System.Security.Cryptography;

namespace Infrastructure.Persistence.Security
{
    /// <summary>
    /// تجزئة كلمات المرور بـ PBKDF2-HMAC-SHA256.
    /// الصيغة الحديثة: pbkdf2-sha256$&lt;iterations&gt;$&lt;hexSalt&gt;$&lt;hexHash&gt; (600,000 تكرار).
    /// الصيغة القديمة المدعومة للتحقق فقط: &lt;hexHash&gt;-&lt;hexSalt&gt; (10,000 تكرار)
    /// وتُستبدل تلقائيًا عند أول تسجيل دخول ناجح.
    /// </summary>
    public class PasswordHasher : IPasswordHasher
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int CurrentIterations = 600_000;
        private const int LegacyIterations = 10_000;
        private const string AlgorithmPrefix = "pbkdf2-sha256";
        private const char FormatSeparator = '$';

        private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA256;
        private static readonly string DummyHash = CreateDummyHash();

        public string Hash(string inputPassword)
        {
            ArgumentNullException.ThrowIfNull(inputPassword);

            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            var hash = Rfc2898DeriveBytes.Pbkdf2(
                inputPassword, salt, CurrentIterations, Algorithm, HashSize);

            return string.Join(
                FormatSeparator,
                AlgorithmPrefix,
                CurrentIterations.ToString(CultureInfo.InvariantCulture),
                Convert.ToHexString(salt),
                Convert.ToHexString(hash));
        }

        public bool Verify(string inputPassword, string hashedPassword)
        {
            // قيمة فارغة أو بصيغة قديمة/تالفة: لا تُسقط الطلب، اعتبرها غير مطابقة.
            if (string.IsNullOrWhiteSpace(inputPassword) || string.IsNullOrWhiteSpace(hashedPassword))
                return false;

            if (hashedPassword.StartsWith(AlgorithmPrefix + FormatSeparator, StringComparison.Ordinal))
                return VerifyCurrentFormat(inputPassword, hashedPassword);

            return VerifyLegacyFormat(inputPassword, hashedPassword);
        }

        public void VerifyDummy(string inputPassword)
        {
            Verify(inputPassword, DummyHash);
        }

        public bool NeedsRehash(string hashedPassword)
        {
            if (string.IsNullOrWhiteSpace(hashedPassword) ||
                !hashedPassword.StartsWith(AlgorithmPrefix + FormatSeparator, StringComparison.Ordinal))
            {
                return true;
            }

            var parts = hashedPassword.Split(FormatSeparator);
            return parts.Length != 4 ||
                   !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations) ||
                   iterations < CurrentIterations;
        }

        private static bool VerifyCurrentFormat(string inputPassword, string hashedPassword)
        {
            var parts = hashedPassword.Split(FormatSeparator);
            if (parts.Length != 4)
                return false;

            if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations) ||
                iterations < 1)
            {
                return false;
            }

            byte[] salt;
            byte[] expectedHash;

            try
            {
                salt = Convert.FromHexString(parts[2]);
                expectedHash = Convert.FromHexString(parts[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            if (salt.Length < 8 || expectedHash.Length < 16)
                return false;

            var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                inputPassword, salt, iterations, Algorithm, expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }

        private static bool VerifyLegacyFormat(string inputPassword, string hashedPassword)
        {
            var parts = hashedPassword.Split('-');
            if (parts.Length != 2)
                return false;

            try
            {
                var expectedHash = Convert.FromHexString(parts[0]);
                var salt = Convert.FromHexString(parts[1]);

                if (salt.Length < 8 || expectedHash.Length != HashSize)
                    return false;

                var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                    inputPassword, salt, LegacyIterations, Algorithm, HashSize);

                return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static string CreateDummyHash()
        {
            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            var hash = Rfc2898DeriveBytes.Pbkdf2(
                "Dummy@Password#12345", salt, CurrentIterations, Algorithm, HashSize);

            return string.Join(
                FormatSeparator,
                AlgorithmPrefix,
                CurrentIterations.ToString(CultureInfo.InvariantCulture),
                Convert.ToHexString(salt),
                Convert.ToHexString(hash));
        }
    }
}
