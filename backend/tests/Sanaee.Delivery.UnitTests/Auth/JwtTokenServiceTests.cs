using System.IdentityModel.Tokens.Jwt;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using Infrastructure.Persistence.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Auth;

public sealed class JwtTokenServiceTests
{
    [Fact]
    public void CreateAccessToken_UsesActiveKeyId_AndIncludesExpectedClaims()
    {
        var service = new JwtTokenService(Options.Create(TestSecurity.JwtSettings(activeKeyId: "k2")));
        var user = NewUser();

        var sessionId = Guid.NewGuid();
        var before = SystemClock.UtcNow;
        var result = service.CreateAccessToken(user, providerId: 55, sessionId);
        var after = SystemClock.UtcNow;

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);

        Assert.Equal("k2", jwt.Header.Kid);
        Assert.Equal(TestSecurity.JwtIssuer, jwt.Issuer);
        Assert.Equal(TestSecurity.JwtAudience, jwt.Audiences.Single());
        Assert.Equal("7", jwt.Claims.Single(c => c.Type == "sub").Value);
        Assert.Equal("Provider", jwt.Claims.Single(c => c.Type == "role").Value);
        Assert.Equal("Sara Ali", jwt.Claims.Single(c => c.Type == "name").Value);
        Assert.Equal("sara@example.com", jwt.Claims.Single(c => c.Type == "email").Value);
        Assert.Equal("55", jwt.Claims.Single(c => c.Type == "provider_id").Value);
        Assert.Equal("stamp-1", jwt.Claims.Single(c => c.Type == "stamp").Value);
        Assert.Equal(sessionId.ToString("N"), jwt.Claims.Single(c => c.Type == "sid").Value);
        Assert.False(string.IsNullOrWhiteSpace(jwt.Claims.Single(c => c.Type == "jti").Value));
        Assert.InRange(result.ExpiresAtUtc, before.AddMinutes(14), after.AddMinutes(16));

        // التوكن موقّع بالمفتاح النشط k2 وليس بالمفتاح القديم k1.
        var handler = new JwtSecurityTokenHandler();
        handler.ValidateToken(result.Token, ValidationParameters(TestSecurity.JwtKey2), out _);
        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(result.Token, ValidationParameters(TestSecurity.JwtKey1), out _));
    }

    [Fact]
    public void CreateAccessToken_WithLegacySingleSigningKey_UsesDefaultKid()
    {
        var settings = new JwtSettings
        {
            Issuer = TestSecurity.JwtIssuer,
            Audience = TestSecurity.JwtAudience,
            SigningKey = TestSecurity.JwtKey1,
            AccessTokenMinutes = 15,
            RefreshTokenDays = 14
        };
        var service = new JwtTokenService(Options.Create(settings));

        var result = service.CreateAccessToken(NewUser(), providerId: null);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.Equal(JwtSettings.LegacyKeyId, jwt.Header.Kid);
        Assert.DoesNotContain(jwt.Claims, c => c.Type == "provider_id");
        Assert.DoesNotContain(jwt.Claims, c => c.Type == "sid");
        Assert.Equal("stamp-1", jwt.Claims.Single(c => c.Type == "stamp").Value);

        var handler = new JwtSecurityTokenHandler();
        handler.ValidateToken(result.Token, ValidationParameters(TestSecurity.JwtKey1), out _);
    }

    [Fact]
    public void Settings_GetSigningKeys_And_GetActiveKeyId_SupportBothConfigShapes()
    {
        var multi = TestSecurity.JwtSettings(activeKeyId: "k1");
        Assert.Equal(2, multi.GetSigningKeys().Count);
        Assert.Equal("k1", multi.GetActiveKeyId());
        Assert.Contains(multi.GetSigningKeys(), k => k.Kid == "k1" && k.Key == TestSecurity.JwtKey1);

        var legacy = new JwtSettings { SigningKey = TestSecurity.JwtKey1 };
        var key = Assert.Single(legacy.GetSigningKeys());
        Assert.Equal(JwtSettings.LegacyKeyId, key.Kid);
        Assert.Equal(TestSecurity.JwtKey1, key.Key);
        Assert.Equal(JwtSettings.LegacyKeyId, legacy.GetActiveKeyId());

        var empty = new JwtSettings();
        Assert.Empty(empty.GetSigningKeys());
    }

    [Fact]
    public void CreateRefreshToken_IsOpaqueThreePartToken_WithMatchingHashAndExpiry()
    {
        var service = TestSecurity.TokenService();
        var user = NewUser();

        var before = SystemClock.UtcNow;
        var first = service.CreateRefreshToken(user);
        var second = service.CreateRefreshToken(user);
        var after = SystemClock.UtcNow;

        Assert.NotEqual(first.Token, second.Token);
        Assert.Equal(64, first.TokenHash.Length);
        Assert.Equal(first.TokenHash, service.HashRefreshToken(first.Token));

        var parts = first.Token.Split('.');
        Assert.Equal(3, parts.Length);
        Assert.Equal("7", parts[0]);
        Assert.Equal(user.SecurityStamp, parts[1]);
        Assert.False(string.IsNullOrWhiteSpace(parts[2]));
        Assert.NotEqual(first.Token, first.TokenHash);

        Assert.True(service.TryParseRefreshToken(first.Token, out var payload));
        Assert.NotNull(payload);
        Assert.Equal(7, payload!.UserId);
        Assert.Equal(user.SecurityStamp, payload.SecurityStamp);

        Assert.InRange(first.ExpiresAtUtc, before.AddDays(13), after.AddDays(15));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1.stamp")]
    [InlineData("1.stamp.random.extra")]
    [InlineData("x.stamp.random")]
    [InlineData("1..random")]
    [InlineData("1.   .random")]
    public void TryParseRefreshToken_RejectsMalformedTokens(string token)
    {
        var service = TestSecurity.TokenService();

        Assert.False(service.TryParseRefreshToken(token, out var payload));
        Assert.Null(payload);
    }

    private static TokenValidationParameters ValidationParameters(string keyBase64) => new TokenValidationParameters()
    {
        ValidateIssuer = true,
        ValidIssuer = TestSecurity.JwtIssuer,
        ValidateAudience = true,
        ValidAudience = TestSecurity.JwtAudience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(keyBase64)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30)
    };

    private static User NewUser() => new()
    {
        UserId = 7,
        FirstName = "Sara",
        LastName = "Ali",
        Email = "sara@example.com",
        Type = UserType.Provider,
        SecurityStamp = "stamp-1",
        IsActive = true
    };
}
