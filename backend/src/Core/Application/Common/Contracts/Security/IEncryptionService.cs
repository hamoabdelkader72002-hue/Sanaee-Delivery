

namespace Core.Application.Common.Contracts.Security
{
    public interface IEncryptionService
    {
        public string Encrypt(string plainText);
        public string Decrypt(string encryptedText);
    }
}
