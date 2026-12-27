namespace Infrastructure.Persistence.Security
{
    public class EncryptionSettings
    {
        public const string SectionName = "Encryption";
        public string MasterKey { get; set; } = string.Empty;
        public string LookupKey { get; set; } = string.Empty;
    }
}
