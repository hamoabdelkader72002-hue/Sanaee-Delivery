using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Sanaee.Delivery.UnitTests.Contract;

namespace Sanaee.Delivery.UnitTests.Auth;

/// <summary>
/// ترويسات الـ Reverse Proxy: لا تُقبل إلا من وكلاء موثوقين مضبوطين في الإعدادات،
/// وForwardLimit=1 يمنع تزوير عناوين إضافية، وHSTS يجب أن يرى https بعد معالجة الترويسات.
/// </summary>
public sealed class ForwardedHeadersTests
{
    private const string TrustedProxyIp = "198.51.100.10";
    private const string ClientIp = "203.0.113.50";

    [Fact]
    public async Task WithoutConfiguredProxies_ForwardedHeadersFromArbitraryIp_AreIgnored()
    {
        using var factory = new ApiWebApplicationFactory();
        var options = factory.Services.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        Assert.Equal(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto, options.ForwardedHeaders);
        Assert.Equal(1, options.ForwardLimit);
        // القيم الافتراضية (loopback) تبقى موجودة حتى لا تصبح القائمتان فارغتين
        // (القائمتان الفارغتان تعنيان الثقة بكل الوكلاء في ASP.NET Core).
        Assert.True(options.KnownProxies.Count > 0 || options.KnownIPNetworks.Count > 0);

        var context = await InvokeForwardedHeadersAsync(options, remoteIp: TrustedProxyIp, forwardedFor: ClientIp);

        Assert.Equal(TrustedProxyIp, context.Connection.RemoteIpAddress!.ToString());
        Assert.Equal("http", context.Request.Scheme);
    }

    [Fact]
    public async Task ConfiguredProxy_IsTrusted_WhileOtherIpsAreNot()
    {
        using var factory = new ApiWebApplicationFactory(builder =>
            builder.UseSetting("ReverseProxy:KnownProxies:0", TrustedProxyIp));
        var options = factory.Services.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        Assert.Contains(options.KnownProxies, ip => ip.Equals(IPAddress.Parse(TrustedProxyIp)));

        var trusted = await InvokeForwardedHeadersAsync(options, remoteIp: TrustedProxyIp, forwardedFor: ClientIp);
        Assert.Equal(ClientIp, trusted.Connection.RemoteIpAddress!.ToString());
        Assert.Equal("https", trusted.Request.Scheme);

        var untrusted = await InvokeForwardedHeadersAsync(options, remoteIp: "198.51.100.11", forwardedFor: ClientIp);
        Assert.Equal("198.51.100.11", untrusted.Connection.RemoteIpAddress!.ToString());
        Assert.Equal("http", untrusted.Request.Scheme);
    }

    [Fact]
    public async Task TrustedProxy_SpoofedLeftmostForwardedForEntries_DoNotChangeRateLimitPartition()
    {
        using var factory = CreateTrustedProxyFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        for (var requestNumber = 1; requestNumber <= 20; requestNumber++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh")
            {
                Content = JsonContent.Create(new { refreshToken = "1.somestamp.unknown" })
            };
            // العميل يحاول تزوير أول عنصر؛ الـ Proxy أضاف عنوانه الحقيقي في آخر القائمة.
            request.Headers.Add("X-Forwarded-For", $"10.0.0.{requestNumber}, {ClientIp}");

            var allowed = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        using var finalRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh")
        {
            Content = JsonContent.Create(new { refreshToken = "1.somestamp.unknown" })
        };
        finalRequest.Headers.Add("X-Forwarded-For", ClientIp);

        var rejected = await client.SendAsync(finalRequest);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }

    [Fact]
    public async Task HstsHeader_IsAdded_WhenTrustedProxyTerminatesHttps()
    {
        using var factory = CreateTrustedProxyFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await SendHttpsThroughProxyAsync(client);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.Contains("Strict-Transport-Security"));
    }

    [Fact]
    public async Task HstsHeader_IsNotAdded_WhenForwardedProtoComesFromUntrustedSource()
    {
        using var factory = new ApiWebApplicationFactory(builder =>
            builder.ConfigureServices(services =>
                services.AddSingleton<IStartupFilter>(
                    new AuthHttpTestHelpers.FixedRemoteIpStartupFilter("198.51.100.11"))));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await SendHttpsThroughProxyAsync(client);

        Assert.False(response.Headers.Contains("Strict-Transport-Security"));
    }

    private static ApiWebApplicationFactory CreateTrustedProxyFactory() =>
        new(builder =>
        {
            builder.UseSetting("ReverseProxy:KnownProxies:0", TrustedProxyIp);
            builder.ConfigureServices(services =>
                services.AddSingleton<IStartupFilter>(
                    new AuthHttpTestHelpers.FixedRemoteIpStartupFilter(TrustedProxyIp)));
        });

    private static async Task<HttpResponseMessage> SendHttpsThroughProxyAsync(HttpClient client)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Host = "api.sanaee.test";
        request.Headers.Add("X-Forwarded-For", ClientIp);
        request.Headers.Add("X-Forwarded-Proto", "https");
        return await client.SendAsync(request);
    }

    private static async Task<DefaultHttpContext> InvokeForwardedHeadersAsync(
        ForwardedHeadersOptions options,
        string remoteIp,
        string forwardedFor)
    {
        var middleware = new ForwardedHeadersMiddleware(
            _ => Task.CompletedTask,
            NullLoggerFactory.Instance,
            Options.Create(options));

        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(remoteIp);
        context.Request.Scheme = "http";
        context.Request.Headers["X-Forwarded-For"] = forwardedFor;
        context.Request.Headers["X-Forwarded-Proto"] = "https";

        await middleware.Invoke(context);
        return context;
    }
}
