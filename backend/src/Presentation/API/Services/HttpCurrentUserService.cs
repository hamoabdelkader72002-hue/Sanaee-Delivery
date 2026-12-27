using Application.Common.Contracts;
using Core.Application.Common.Exceptions;
using System.Security.Claims;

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

        public int? ProviderId =>
               int.TryParse(HttpContext?.User?.FindFirstValue("provider_id"), out var id) ? id : null;

        public bool IsInRole(string role) =>
            HttpContext?.User?.IsInRole(role) == true;

        public int GetRequiredUserId() =>
               int.TryParse(UserId, out var id) && id > 0
                ? id
                : throw new UnauthorizedException(ErrorMessages.InvalidCredentials);
    }
}
