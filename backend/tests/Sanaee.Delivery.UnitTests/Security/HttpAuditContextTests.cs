using System.Net;
using System.Security.Claims;
using API.Services;
using Core.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace Sanaee.Delivery.UnitTests.Security;

public sealed class HttpAuditContextTests
{
    [Fact]
    public void IpAddress_ReadsRemoteIp_AndIgnoresRawForwardedHeader()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = IPAddress.Parse("198.51.100.10");
        httpContext.Request.Headers["X-Forwarded-For"] = "203.0.113.7";

        var auditContext = new HttpAuditContext(new HttpContextAccessor { HttpContext = httpContext });

        // الترويسة الخام لا تُقرأ مباشرة؛ ForwardedHeadersMiddleware فقط من يحدّث RemoteIpAddress
        // ومن وكلاء موثوقين.
        Assert.Equal("198.51.100.10", auditContext.IpAddress);
    }

    [Fact]
    public void ActorAndUserAgent_AreReadFromClaimsAndHeaders()
    {
        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim("sub", "42"),
                new Claim("role", nameof(UserType.Provider))
            },
            authenticationType: "Test");

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(identity)
        };
        httpContext.Request.Headers.UserAgent = "AuditTests/1.0";

        var auditContext = new HttpAuditContext(new HttpContextAccessor { HttpContext = httpContext });

        Assert.Equal(42, auditContext.ActorId);
        Assert.Equal(UserType.Provider, auditContext.ActorRole);
        Assert.Equal("AuditTests/1.0", auditContext.UserAgent);
    }

    [Fact]
    public void MissingHttpContext_ReturnsNulls()
    {
        var auditContext = new HttpAuditContext(new HttpContextAccessor());

        Assert.Null(auditContext.ActorId);
        Assert.Null(auditContext.ActorRole);
        Assert.Null(auditContext.IpAddress);
        Assert.Null(auditContext.UserAgent);
    }
}
