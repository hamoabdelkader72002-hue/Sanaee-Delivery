using Core.Application.Common.Contracts.Security;
using System.Security.Cryptography;

namespace Persistence.Security
{
    public class PasswordHasher : IPasswordHasher
    {

        private const int saltSize = 16;
        private const int hashSize = 32;
        private const int iterations = 10000;

        private static readonly HashAlgorithmName algorithm = HashAlgorithmName.SHA256;



        public string Hash(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(saltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, algorithm, hashSize);

            return $"{Convert.ToHexString(hash)}-{Convert.ToHexString(salt)}";
        }

        public bool Verify(string inputPassword, string hashedPassword)
        {
            // قيمة فارغة أو بصيغة قديمة/تالفة: لا تُسقط الطلب، اعتبرها غير مطابقة.
            if (string.IsNullOrWhiteSpace(inputPassword) || string.IsNullOrWhiteSpace(hashedPassword))
                return false;

            var parts = hashedPassword.Split('-');
            if (parts.Length != 2)
                return false;

            try
            {
                byte[] salt = Convert.FromHexString(parts[1]);
                byte[] hash = Convert.FromHexString(parts[0]);

                byte[] inputHash = Rfc2898DeriveBytes.Pbkdf2(inputPassword, salt, iterations, algorithm, hashSize);

                return CryptographicOperations.FixedTimeEquals(inputHash, hash);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
