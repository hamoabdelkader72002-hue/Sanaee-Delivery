using Core.Domain.Enums;

namespace Core.Application.Features.AuditLogs.Dtos
{
    /// <summary>
    /// سجل تدقيق كما تعرضه لوحة الإدارة: الإجراء والكيان والمنفّذ
    /// مع بيانات أمنية إضافية (IP / User-Agent).
    /// </summary>
    public class AuditLogDto
    {
        public int LogId { get; set; }
        public EntityName EntityName { get; set; }
        public int EntityId { get; set; }
        public ActionType Action { get; set; }
        public string Reason { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }

        public int? PerformedById { get; set; }
        public string? PerformedByFirstName { get; set; }
        public string? PerformedByLastName { get; set; }
        public string? PerformedByEmail { get; set; }
        public UserType? PerformedByType { get; set; }
        public bool PerformedByIsActive { get; set; }
        public bool PerformedByIsDeleted { get; set; }

        public bool IsSelfAction { get; set; }
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }
    }

    /// <summary>إحصاءات مختصرة تُحسب على نفس فلاتر القائمة.</summary>
    public class AuditLogSummaryDto
    {
        public int TotalCount { get; set; }

        /// <summary>
        /// الإجراءات التي نفّذها مستخدم من نوع Admin فعلًا.
        /// لا تُحسب إجراءات المزوّد أو أي إجراء غير ذاتي كإجراء إداري.
        /// </summary>
        public int AdminActions { get; set; }

        public int SelfActions { get; set; }
        public int Last24Hours { get; set; }
        public int DistinctEntities { get; set; }
    }

    /// <summary>صفحة سجل التدقيق مع الإحصاءات الخاصة بالفلاتر الحالية.</summary>
    public class AuditLogPageDto
    {
        public IReadOnlyList<AuditLogDto> Items { get; set; } = Array.Empty<AuditLogDto>();
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public bool HasPreviousPage { get; set; }
        public bool HasNextPage { get; set; }
        public AuditLogSummaryDto Summary { get; set; } = new();
    }
}
