using Core.Application.Features.AuditLogs.Dtos;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.AuditLogs.Queries.GetAuditLogs
{
    /// <summary>
    /// قائمة سجل التدقيق للوحة الإدارة مع البحث والفلاتر والترقيم.
    /// التواريخ تُرسل كتواريخ ميلادية (yyyy-MM-dd) ويُضمّن يوم النهاية كاملًا.
    /// </summary>
    public sealed record GetAuditLogsQuery(
        int PageNumber = 1,
        int PageSize = 20,
        string? SearchTerm = null,
        EntityName? EntityName = null,
        ActionType? Action = null,
        bool? IsSelfAction = null,
        DateTime? FromDate = null,
        DateTime? ToDate = null
    ) : IRequest<AuditLogPageDto>;
}
