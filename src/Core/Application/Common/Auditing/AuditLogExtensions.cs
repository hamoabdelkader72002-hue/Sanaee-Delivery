using Core.Application.Common.Contracts;
using Core.Domain.Entities;

namespace Core.Application.Common.Auditing
{
    public static class AuditLogExtensions
    {
        /// <summary>
        /// يملأ IP وUser-Agent من سياق الطلب الحالي دون استبدال قيم صريحة موجودة.
        /// </summary>
        public static AuditLog WithRequestContext(this AuditLog log, IAuditContext? auditContext)
        {
            if (auditContext is null)
                return log;

            log.IpAddress ??= auditContext.IpAddress;
            log.UserAgent ??= auditContext.UserAgent;

            return log;
        }
    }
}
