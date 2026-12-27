using System.IdentityModel.Tokens.Jwt;
using System.Net;
using Core.Application.Common.Contracts.Security;
using Core.Domain.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Sanaee.Delivery.UnitTests.Contract;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Auth;

/// <summary>
/// تدوير مفاتيح JWT عبر HTTP: التوكنات الجديدة تُوقَّع بالمفتاح النشط (kid)،
/// والمفتاح القديم يبقى مقبولًا للتحقق حتى تنتهي صلاحية توكناته.
/// </summary>
public sealed class JwtKeyRotationContractTests
{
    [Fact]
    public async Task Api_SignsNewTokensWithActiveKid_AndAcceptsTokensSignedByRetiredKey()
    {
        using var factory = CreateFactory();
        var (user, sessionId) = factory.EnsureUserSession(1001, nameof(UserType.Customer));
        var tokenService = factory.Services.GetRequiredService<ITokenService>();

        var issued = tokenService.CreateAccessToken(user, providerId: null, sessionId);
        var issuedJwt = new JwtSecurityTokenHandler().ReadJwtToken(issued.Token);

        Assert.Equal("k2", issuedJwt.Header.Kid);

        using (var activeClient = factory.CreateClientWithToken(issued.Token))
        {
            var response = await activeClient.GetAsync("/api/Addresses/all");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var retiredToken = factory.CreateSignedToken(
            user.UserId,
            nameof(UserType.Customer),
            user.SecurityStamp,
            sessionId,
            keyBase64: TestSecurity.JwtKey1,
            kid: "k1");

        using (var retiredClient = factory.CreateClientWithToken(retiredToken))
        {
            var response = await retiredClient.GetAsync("/api/Addresses/all");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task Api_RejectsUnknownKid_AndTokenWhoseKidDoesNotMatchItsSigningKey()
    {
        using var factory = CreateFactory();
        var (user, sessionId) = factory.EnsureUserSession(1001, nameof(UserType.Customer));

        var unknownKid = factory.CreateSignedToken(
            user.UserId,
            nameof(UserType.Customer),
            user.SecurityStamp,
            sessionId,
            keyBase64: TestSecurity.JwtKey2,
            kid: "k9");
        using (var client = factory.CreateClientWithToken(unknownKid))
        {
            var response = await client.GetAsync("/api/Addresses/all");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        // موقّع بالمفتاح القديم k1 لكن الرأس يدّعي أنه k2.
        var mismatchedKid = factory.CreateSignedToken(
            user.UserId,
            nameof(UserType.Customer),
            user.SecurityStamp,
            sessionId,
            keyBase64: TestSecurity.JwtKey1,
            kid: "k2");
        using (var client = factory.CreateClientWithToken(mismatchedKid))
        {
            var response = await client.GetAsync("/api/Addresses/all");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    private static ApiWebApplicationFactory CreateFactory() =>
        new(builder =>
        {
            builder.UseSetting("Jwt:Keys:0:Kid", "k1");
            builder.UseSetting("Jwt:Keys:0:Key", TestSecurity.JwtKey1);
            builder.UseSetting("Jwt:Keys:1:Kid", "k2");
            builder.UseSetting("Jwt:Keys:1:Key", TestSecurity.JwtKey2);
            builder.UseSetting("Jwt:ActiveKeyId", "k2");
        });
}
