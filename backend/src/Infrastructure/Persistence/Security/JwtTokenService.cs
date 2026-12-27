using Core.Application.Common.Contracts.Security;
using Core.Domain.Entities;
using Core.Domain.Time;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Persistence.Security
{
    public class JwtTokenService(IOptions<JwtSettings> options) : ITokenService
    {
        private readonly JwtSettings _settings = options.Value;
        public AccessTokenResult CreateAccessToken(User user, int? providerId, Guid? sessionId = null)
        {
            var now = SystemClock.UtcNow;
            var expires = now.AddMinutes(_settings.AccessTokenMinutes);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
                new("role", user.Type.ToString()),
                new("name", $"{user.FirstName} {user.LastName}".Trim()),
                new(JwtRegisteredClaimNames.Email, user.Email),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                // يُقارن مع SecurityStamp الحالي في قاعدة البيانات عند كل طلب:
                // تغيير كلمة المرور/إعادة استخدام Refresh Token يدوّره فيُبطل التوكن فورًا.
                new("stamp", user.SecurityStamp),
            };

            if (providerId is not null)
                claims.Add(new Claim("provider_id", providerId.Value.ToString()));

            // معرّف جلسة الـ Refresh Token المرتبط بهذا التوكن:
            // إبطال الجلسة (Logout/تغيير كلمة المرور/إعادة الاستخدام) يُبطل التوكن فورًا.
            if (sessionId is Guid sid)
                claims.Add(new Claim("sid", sid.ToString("N")));

            var activeKeyId = _settings.GetActiveKeyId();
            var active = _settings.GetSigningKeys().Single(k => k.Kid == activeKeyId);
            var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(active.Key))
            {
                KeyId = active.Kid          // ⇒ JwtSecurityTokenHandler يضع "kid" في رأس التوكن تلقائيًا
            };
            var creds = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var jwt = new JwtSecurityToken(
                issuer: _settings.Issuer,
                audience: _settings.Audience,
                claims: claims,
                notBefore: now,
                expires: expires,
                signingCredentials: creds
            );

            return new AccessTokenResult(
                new JwtSecurityTokenHandler().WriteToken(jwt),
                expires
            );
        }

        public RefreshTokenResult CreateRefreshToken(User user)
        {
            var now = SystemClock.UtcNow;
            var expires = now.AddDays(_settings.RefreshTokenDays);

            var random = Base64UrlEncoder.Encode(
                RandomNumberGenerator.GetBytes(32)
            );

            // userId + securityStamp + random (لا يُخزَّن النص، بل Hash فقط)
            var plain = $"{user.UserId}.{user.SecurityStamp}.{random}";

            return new RefreshTokenResult(
                plain,
                HashRefreshToken(plain),
                expires
            );
        }

        public string HashRefreshToken(string RefreshToken)
                => Convert.ToHexString(
                    SHA256.HashData(Encoding.UTF8.GetBytes(RefreshToken))
            );

        public bool TryParseRefreshToken(string RefreshToken, out RefreshTokenPayload? payload)
        {
            payload = null;
            var parts = RefreshToken.Split('.');
            if (parts.Length != 3) return false;
            if (!int.TryParse(parts[0], out var userId)) return false;
            if (string.IsNullOrWhiteSpace(parts[1])) return false;

            payload = new RefreshTokenPayload(userId, parts[1]);
            return true;
        }
    }
}
