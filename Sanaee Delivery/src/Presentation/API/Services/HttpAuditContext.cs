using System.Security.Claims;
using Core.Application.Common.Contracts;
using Core.Domain.Enums;

namespace API.Services
{
    /// <summary>
    /// يقرأ الفاعل وIP وUser-Agent من الطلب الحالي.
    /// عند تفعيل المصادقة لاحقًا سيُقرأ ActorId/ActorRole من الـ Claims تلقائيًا.
    /// </summary>
    public sealed class HttpAuditContext(IHttpContextAccessor httpContextAccessor) : IAuditContext
    {
        private HttpContext? HttpContext => httpContextAccessor.HttpContext;

        public int? ActorId
        {
            get
            {
                var value = HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? HttpContext?.User?.FindFirstValue("sub");

                return int.TryParse(value, out var id) && id > 0 ? id : null;
            }
        }

        public UserType? ActorRole
        {
            get
            {
                var value = HttpContext?.User?.FindFirstValue(ClaimTypes.Role)
                            ?? HttpContext?.User?.FindFirstValue("role");

                return Enum.TryParse<UserType>(value, ignoreCase: true, out var role)
                    ? role
                    : null;
            }
        }

        public string? IpAddress
        {
            get
            {
                var forwarded = HttpContext?.Request.Headers["X-Forwarded-For"].ToString();

                if (!string.IsNullOrWhiteSpace(forwarded))
                    return forwarded.Split(',', StringSplitOptions.RemoveEmptyEntries)[0].Trim();

                var remoteIp = HttpContext?.Connection.RemoteIpAddress?.ToString();
                return string.IsNullOrWhiteSpace(remoteIp) ? null : remoteIp;
            }
        }

        public string? UserAgent
        {
            get
            {
                var value = HttpContext?.Request.Headers.UserAgent.ToString();
                return string.IsNullOrWhiteSpace(value) ? null : value;
            }
        }
    }
}
