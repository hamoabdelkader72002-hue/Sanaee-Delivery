

namespace Core.Domain.Entities
{
    public class UserPhone
    {
        public int PhoneId { get; set; }
        public string EncryptedPhoneNumber { get; set; } = string.Empty;
        public string PhoneNumberHash { get; set; } = string.Empty;
        public string PhoneNumberLast4 { get; set; } = string.Empty;
        public bool IsDefault { get; set; } = false;


        public int UserId { get; set; }
        public User User { get; set; } = null!;
    }
}
