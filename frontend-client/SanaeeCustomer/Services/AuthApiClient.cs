using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SanaeeCustomer.Services;

/// <summary>
/// عميل مسارات المصادقة (login / refresh / logout) — يستخدم HttpClient مستقلاً
/// بدون AuthMessageHandler لتجنّب أي حلقة لا نهائية عند التجديد.
/// </summary>
public sealed class AuthApiClient
{
    private readonly HttpClient _http;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public AuthApiClient(HttpClient http) => _http = http;

    public string? LastError { get; private set; }

    public async Task<AuthResultDto?> LoginAsync(string emailOrPhone, string password, CancellationToken ct = default)
    {
        try
        {
            using var response = await _http.PostAsJsonAsync(
                "api/auth/login",
                new { emailOrPhone, password },
                Json,
                ct);

            return await ReadAuthResultAsync(response, ct);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return null;
        }
    }

    public async Task<AuthResultDto?> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        try
        {
            using var response = await _http.PostAsJsonAsync(
                "api/auth/refresh",
                new { refreshToken },
                Json,
                ct);

            return await ReadAuthResultAsync(response, ct);
        }
        catch
        {
            return null;
        }
    }

    public async Task LogoutAsync(string? accessToken, string? refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/logout");
            if (!string.IsNullOrWhiteSpace(accessToken))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            request.Content = JsonContent.Create(new { refreshToken }, options: Json);
            await _http.SendAsync(request, ct);
        }
        catch
        {
            // تسجيل الخروج محليًا يحدث على أي حال
        }
    }

    private async Task<AuthResultDto?> ReadAuthResultAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var json = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            LastError = ExtractError(json) ?? $"HTTP {(int)response.StatusCode}";
            return null;
        }

        LastError = null;

        if (string.IsNullOrWhiteSpace(json) || json == "null")
            return null;

        return JsonSerializer.Deserialize<AuthResultDto>(json, Json);
    }

    private static string? ExtractError(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                return detail.GetString();

            if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                return title.GetString();
        }
        catch
        {
            // ليس JSON
        }

        return null;
    }
}