namespace Infrastructure.Persistence.Security
{
    public class JwtKey
    {
        public string Kid { get; set; } = "";
        public string Key { get; set; } = "";
    }

    public class JwtSettings
    {
        public const string SectionName = "Jwt";

        /// <summary>معرّف المفتاح الذي يُستخدم تلقائيًا عند الإعداد بالمفتاح الواحد القديم.</summary>
        public const string LegacyKeyId = "default";

        public string Issuer { get; set; } = "";
        public string Audience { get; set; } = "";
        public string ActiveKeyId { get; set; } = "";
        public List<JwtKey> Keys { get; set; } = new();

        /// <summary>مفتاح التوقيع الواحد (الوضع القديم). يبقى مدعومًا للتوافق مع الإعدادات الحالية.</summary>
        public string SigningKey { get; set; } = "";

        public int AccessTokenMinutes { get; set; } = 15;
        public int RefreshTokenDays { get; set; } = 14;

        /// <summary>
        /// كل مفاتيح التوقيع المتاحة: إما قائمة Keys (لدعم التدوير)،
        /// أو المفتاح الواحد القديم SigningKey بمعرّف ثابت.
        /// </summary>
        public IReadOnlyList<JwtKey> GetSigningKeys()
        {
            if (Keys is { Count: > 0 })
                return Keys;

            return string.IsNullOrWhiteSpace(SigningKey)
                ? Array.Empty<JwtKey>()
                : new[] { new JwtKey { Kid = LegacyKeyId, Key = SigningKey } };
        }

        /// <summary>معرّف المفتاح النشِط المستخدم لتوقيع التوكنات الجديدة.</summary>
        public string GetActiveKeyId()
            => Keys is { Count: > 0 } ? ActiveKeyId : LegacyKeyId;
    }
}
