using Core.Domain.Enums;

namespace Core.Application.Features.Auth.Dtos
{
    public sealed record AuthResultDto(
        string AccessToken, DateTime AccessTokenExpiresAtUtc,
        string RefreshToken, DateTime RefreshTokenExpiresAtUtc,
        int UserId, UserType UserType, string FullName);
    
}
