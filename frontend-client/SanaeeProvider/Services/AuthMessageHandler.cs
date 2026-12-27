using System.Net;
using System.Net.Http.Headers;

namespace SanaeeProvider.Services;

/// <summary>
/// يضيف ترويسة Authorization لكل طلب، ويتعامل مع 401:
/// - يجرّب تجديد التوكن مرة واحدة (Single-flight) ثم يعيد الطلب.
/// - إن فشل التجديد: يمسح الجلسة ويُطلق التوجيه لصفحة الدخول.
/// </summary>
public sealed class AuthMessageHandler : DelegatingHandler
{
    private readonly AuthSession _session;
    private readonly AuthApiClient _authApi;
    private readonly AuthStateProvider _authState;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public AuthMessageHandler(AuthSession session, AuthApiClient authApi, AuthStateProvider authState)
    {
        _session = session;
        _authApi = authApi;
        _authState = authState;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var path = request.RequestUri?.AbsolutePath ?? string.Empty;
        var isAuthEndpoint =
            path.Contains("api/auth/login", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("api/auth/refresh", StringComparison.OrdinalIgnoreCase);

        byte[]? body = request.Content is null ? null : await request.Content.ReadAsByteArrayAsync(ct);

        if (!isAuthEndpoint && _session.IsAuthenticated)
        {
            if (_session.IsAccessTokenExpired)
            {
                if (!await TryRefreshAsync(ct))
                {
                    ExpireSession();
                    return new HttpResponseMessage(HttpStatusCode.Unauthorized) { RequestMessage = request };
                }
            }

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);
        }

        var tokenUsed = _session.AccessToken;
        var response = await base.SendAsync(request, ct);

        if (!isAuthEndpoint && response.StatusCode == HttpStatusCode.Unauthorized && _session.IsAuthenticated)
        {
            if (await TryRefreshAsync(ct, tokenUsed))
            {
                response.Dispose();

                using var retry = CloneRequest(request, body);
                retry.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);
                return await base.SendAsync(retry, ct);
            }

            response.Dispose();
            ExpireSession();
            return new HttpResponseMessage(HttpStatusCode.Unauthorized) { RequestMessage = request };
        }

        return response;
    }

    private void ExpireSession()
    {
        _session.Expire();
        _authState.NotifyChanged();
    }

    private async Task<bool> TryRefreshAsync(CancellationToken ct, string? tokenSeenByCaller = null)
    {
        await _refreshLock.WaitAsync(ct);

        try
        {
            // طلب آخر جدّد التوكن بالفعل
            if (tokenSeenByCaller is not null && _session.AccessToken != tokenSeenByCaller && _session.IsAuthenticated)
                return true;

            if (_session.IsAuthenticated && !_session.IsAccessTokenExpired)
                return true;

            var refreshToken = _session.RefreshToken;
            if (string.IsNullOrWhiteSpace(refreshToken) || _session.IsRefreshTokenExpired)
                return false;

            var result = await _authApi.RefreshAsync(refreshToken, ct);
            if (result is null)
                return false;

            _session.Set(result);
            _authState.NotifyChanged();
            return true;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private static HttpRequestMessage CloneRequest(HttpRequestMessage original, byte[]? body)
    {
        var clone = new HttpRequestMessage(original.Method, original.RequestUri);

        foreach (var header in original.Headers)
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);

        if (body is not null)
        {
            var content = new ByteArrayContent(body);

            if (original.Content is not null)
            {
                foreach (var header in original.Content.Headers)
                    content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            clone.Content = content;
        }

        return clone;
    }
}