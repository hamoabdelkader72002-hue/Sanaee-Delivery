using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Sanaee.Delivery.UnitTests.Contract;

namespace Sanaee.Delivery.UnitTests.Security;

public sealed class SecurityHeadersTests
{
    [Fact]
    public async Task Responses_IncludeSecurityHeaders_IncludingErrorResponses()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var ok = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        AssertSecurityHeaders(ok);

        var unauthorized = await client.GetAsync("/api/Addresses/all");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        AssertSecurityHeaders(unauthorized);
    }

    private static void AssertSecurityHeaders(HttpResponseMessage response)
    {
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("geolocation=()", response.Headers.GetValues("Permissions-Policy").Single());

        var csp = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("default-src 'none'", csp);
        Assert.Contains("frame-ancestors 'none'", csp);
    }
}
