using System.Security.Claims;
using Application.Common.Contracts;

namespace API.Services
{
    /// <summary>
    /// قراءة هوية المستخدم الحالي من Claims دون افتراض وجود مصادقة مفعّلة.
    /// </summary>
    public sealed class HttpCurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
    {
        private HttpContext? HttpContext => httpContextAccessor.HttpContext;

        public string? UserId
        {
            get
            {
                var value = HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? HttpContext?.User?.FindFirstValue("sub");

                return string.IsNullOrWhiteSpace(value) ? null : value;
            }
        }

        public bool IsAuthenticated => HttpContext?.User?.Identity?.IsAuthenticated == true;
    }
}
