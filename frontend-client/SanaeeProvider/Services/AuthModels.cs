using System.Text.Json;

namespace SanaeeProvider.Services;

/// <summary>استجابة POST /api/auth/login و /api/auth/refresh.</summary>
public sealed class AuthResultDto
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAtUtc { get; set; }
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime RefreshTokenExpiresAtUtc { get; set; }
    public int UserId { get; set; }
    public string UserType { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
}

/// <summary>قراءة Claims من JWT (بدون تحقق — التوكن مُتحقَّق منه في الـAPI).</summary>
public static class JwtPayload
{
    public static int? GetInt(string? jwt, string claim)
        => int.TryParse(GetString(jwt, claim), out var value) ? value : null;

    public static string? GetString(string? jwt, string claim)
    {
        if (string.IsNullOrWhiteSpace(jwt)) return null;

        var parts = jwt.Split('.');
        if (parts.Length < 2) return null;

        try
        {
            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            switch (payload.Length % 4)
            {
                case 2: payload += "=="; break;
                case 3: payload += "="; break;
            }

            var bytes = Convert.FromBase64String(payload);
            using var doc = JsonDocument.Parse(bytes);
            if (!doc.RootElement.TryGetProperty(claim, out var element)) return null;

            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString(),
                JsonValueKind.Number => element.GetRawText(),
                _ => null
            };
        }
        catch
        {
            return null;
        }
    }
}