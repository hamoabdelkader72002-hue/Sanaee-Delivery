using Core.Application.Common.Contracts.Security;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Persistence.Security
{
    public class AesGcmEncryptionService : IEncryptionService
    {
        private readonly byte[] encryptionKey;

        public AesGcmEncryptionService(IOptions<EncryptionSettings> options)
        {
            var base64Key = options.Value.MasterKey;

            if (string.IsNullOrWhiteSpace(base64Key))
                throw new InvalidOperationException("Encryption MasterKey is missing from configuration.");

            encryptionKey = Convert.FromBase64String(base64Key);

            if (encryptionKey.Length != 32 && encryptionKey.Length != 24 && encryptionKey.Length != 16)
                throw new InvalidOperationException("Encryption MasterKey must be exactly 32 , 24 or 16 bytes.");
        }

        public string Decrypt(string encryptedText)
        {
            byte[] combined = Convert.FromBase64String(encryptedText);
            byte[] nonce = combined[..12];
            byte[] tag = combined[12..28];
            byte[] cipherBytes = combined[28..];
            byte[] plainBytes = new byte[cipherBytes.Length];

            using var aes = new AesGcm(encryptionKey, tagSizeInBytes: 16);
            aes.Decrypt(nonce, cipherBytes, tag, plainBytes);

            return Encoding.UTF8.GetString(plainBytes);
        }

        public string Encrypt(string plainText)
        {
            byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
            byte[] nonce = RandomNumberGenerator.GetBytes(12);
            byte[] cipherBytes = new byte[plainBytes.Length];
            byte[] tag = new byte[16];

            using var aes = new AesGcm(encryptionKey, tagSizeInBytes: 16);
            aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

            byte[] combined = new byte[nonce.Length + tag.Length + cipherBytes.Length];
            Buffer.BlockCopy(nonce, 0, combined, 0, nonce.Length);
            Buffer.BlockCopy(tag, 0, combined, nonce.Length, tag.Length);
            Buffer.BlockCopy(cipherBytes, 0, combined, nonce.Length + tag.Length, cipherBytes.Length);

            return Convert.ToBase64String(combined);
        }
    }
}
