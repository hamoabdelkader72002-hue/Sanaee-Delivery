using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Sanaee.Delivery.UnitTests.Contract;

namespace Sanaee.Delivery.UnitTests.Auth;

public sealed class RateLimitContractTests
{
    [Fact]
    public async Task AuthPolicy_AfterTwentyRequests_Returns429ProblemDetails_WithRetryAfter()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var payload = new { refreshToken = "1.somestamp.unknown" };

        for (var requestNumber = 1; requestNumber <= 20; requestNumber++)
        {
            var allowed = await client.PostAsJsonAsync("/api/auth/refresh", payload);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Add("X-Correlation-ID", "rate-limit-test");

        var rejected = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        Assert.True(rejected.Headers.TryGetValues("Retry-After", out var retryAfterValues));
        Assert.True(int.Parse(retryAfterValues.Single(), CultureInfo.InvariantCulture) > 0);

        using var document = JsonDocument.Parse(await rejected.Content.ReadAsStringAsync());
        Assert.Equal(429, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("RATE_LIMITED", AuthHttpTestHelpers.GetProblemProperty(document.RootElement, "code"));
        Assert.Equal("rate-limit-test", AuthHttpTestHelpers.GetProblemProperty(document.RootElement, "correlationId"));
        Assert.Equal("rate-limit-test", rejected.Headers.GetValues("X-Correlation-ID").Single());
    }

    [Fact]
    public async Task OtpPolicy_AfterFiveRequests_Returns429()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var payload = new { phoneNumber = "invalid", purpose = "Registration" };

        for (var requestNumber = 1; requestNumber <= 5; requestNumber++)
        {
            var allowed = await client.PostAsJsonAsync("/api/UserPhones/send-otp", payload);
            Assert.NotEqual(HttpStatusCode.TooManyRequests, allowed.StatusCode);
            // الرقم غير الصالح يُرفض في التحقق قبل إرسال أي SMS.
            Assert.Equal(HttpStatusCode.BadRequest, allowed.StatusCode);
        }

        var rejected = await client.PostAsJsonAsync("/api/UserPhones/send-otp", payload);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal(
            "RATE_LIMITED",
            await AuthHttpTestHelpers.ReadProblemPropertyAsync(rejected, "code"));
    }

    [Fact]
    public async Task OtpServiceThrottle_MapsTo429ProblemDetails()
    {
        using var factory = new ApiWebApplicationFactory();
        var cache = factory.Services.GetRequiredService<IMemoryCache>();
        cache.Set("OTP:cooldown:+201012345678", true, TimeSpan.FromMinutes(1));

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.PostAsJsonAsync(
            "/api/UserPhones/send-otp",
            new { phoneNumber = "+201012345678", purpose = "Registration" });

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("RATE_LIMITED", await AuthHttpTestHelpers.ReadProblemPropertyAsync(response, "code"));
    }

    [Fact]
    public async Task VerifyOtpPolicy_AfterFiveRequests_Returns429()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateAuthenticatedClient(1001, "Customer");
        var payload = new { phoneNumber = "+201012345678", code = "123456" };

        for (var requestNumber = 1; requestNumber <= 5; requestNumber++)
        {
            var allowed = await client.PostAsJsonAsync("/api/UserPhones/verify-otp", payload);
            Assert.NotEqual(HttpStatusCode.TooManyRequests, allowed.StatusCode);
        }

        var rejected = await client.PostAsJsonAsync("/api/UserPhones/verify-otp", payload);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("RATE_LIMITED", await AuthHttpTestHelpers.ReadProblemPropertyAsync(rejected, "code"));
    }

    [Fact]
    public async Task SpoofedForwardedFor_FromUntrustedSource_DoesNotBypassAuthPolicy()
    {
        // TestServer يترك RemoteIpAddress فارغًا (وعندها يثق ForwardedHeadersMiddleware بأي ترويسة)،
        // لذا نحاكي اتصالًا من عنوان غير موثوق حتى تُتجاهل X-Forwarded-For المزيفة.
        using var factory = new ApiWebApplicationFactory(builder =>
        {
            builder.UseSetting("ReverseProxy:KnownProxies:0", "198.51.100.10");
            builder.ConfigureServices(services => services.AddSingleton<IStartupFilter>(
                new AuthHttpTestHelpers.FixedRemoteIpStartupFilter("198.51.100.11")));
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        for (var requestNumber = 1; requestNumber <= 20; requestNumber++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh")
            {
                Content = JsonContent.Create(new { refreshToken = "1.somestamp.unknown" })
            };
            request.Headers.Add("X-Forwarded-For", $"203.0.113.{requestNumber}");

            var allowed = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        using var finalRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh")
        {
            Content = JsonContent.Create(new { refreshToken = "1.somestamp.unknown" })
        };
        finalRequest.Headers.Add("X-Forwarded-For", "198.51.100.99");

        var rejected = await client.SendAsync(finalRequest);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }
}
