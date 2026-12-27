using Core.Application.Common.Contracts.Security;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Persistence.Security
{
    public sealed class HmacBlindIndexService : IBlindIndexService
    {
        private readonly byte[] _key;

        public HmacBlindIndexService(IOptions<EncryptionSettings> options)
        {
            var base64Key = options.Value.LookupKey;

            if (string.IsNullOrWhiteSpace(base64Key))
                throw new InvalidOperationException("Encryption LookupKey is missing.");

            _key = Convert.FromBase64String(base64Key);

            if (_key.Length < 32)
                throw new InvalidOperationException("Encryption LookupKey must be at least 32 bytes.");
        }

        public string Compute(string value)
        {
            var normalized = Normalize(value);
            var mac = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(normalized));
            return Convert.ToBase64String(mac);   // 32 بايت → 44 حرف
        }

        // تطبيع موحّد: أرقام فقط
        private static string Normalize(string value)
            => new string((value ?? string.Empty).Where(char.IsDigit).ToArray());
    }
}
