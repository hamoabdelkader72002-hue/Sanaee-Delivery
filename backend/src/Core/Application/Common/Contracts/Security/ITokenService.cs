using Core.Domain.Entities;

namespace Core.Application.Common.Contracts.Security
{
    public sealed record AccessTokenResult(string Token, DateTime ExpiresAtUtc);
    public sealed record RefreshTokenResult(string Token, string TokenHash, DateTime ExpiresAtUtc);
    public sealed record RefreshTokenPayload(int UserId, string SecurityStamp);

    public interface ITokenService
    {
        AccessTokenResult CreateAccessToken(User user, int? providerId, Guid? sessionId = null);
        RefreshTokenResult CreateRefreshToken(User user);
        string HashRefreshToken(string RefreshToken);
        bool TryParseRefreshToken(string RefreshToken, out RefreshTokenPayload? payload);
    }
}
