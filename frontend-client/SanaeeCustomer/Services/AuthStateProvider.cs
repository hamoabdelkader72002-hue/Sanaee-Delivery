using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace SanaeeCustomer.Services;

/// <summary>مزوّد حالة المصادقة لـ Blazor (AuthorizeRouteView) مبني على AuthSession.</summary>
public sealed class AuthStateProvider : AuthenticationStateProvider
{
    private readonly AuthSession _session;

    private static readonly AuthenticationState Anonymous =
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    public AuthStateProvider(AuthSession session) => _session = session;

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (!_session.IsAuthenticated)
            return Task.FromResult(Anonymous);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, _session.UserId.ToString()),
            new(ClaimTypes.Name, _session.FullName ?? string.Empty),
            new(ClaimTypes.Role, _session.Role ?? string.Empty)
        };

        var identity = new ClaimsIdentity(claims, "ServerAuth");
        return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
    }

    public void NotifyChanged()
        => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
}