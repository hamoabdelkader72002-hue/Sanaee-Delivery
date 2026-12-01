using Core.Domain.Time;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.AuditLogs.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.AuditLogs.Queries.GetAuditLogs
{
    public sealed class GetAuditLogsQueryHandler(IUnitOfWork unitOfWork)
        : IRequestHandler<GetAuditLogsQuery, AuditLogPageDto>
    {
        public async Task<AuditLogPageDto> Handle(GetAuditLogsQuery request, CancellationToken cts)
        {
            var pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
            var pageSize = request.PageSize is < 1 or > 200 ? 20 : request.PageSize;

            // IgnoreQueryFilters حتى يظهر المنفّذ المحذوف حذفًا ناعمًا بدل فقدان اسمه.
            var query = unitOfWork.Repository<AuditLog>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var search = request.SearchTerm.Trim();

                // لا نحول المعرّفات إلى نصوص داخل SQL لأن ذلك يمنع استخدام الفهارس
                // ويحوّل الاستعلام إلى Full Scan. إن كان البحث رقمًا نقارنه كرقم مباشرة.
                if (int.TryParse(search, out var numericId))
                {
                    query = query.Where(l =>
                        l.Reason.Contains(search) ||
                        l.LogId == numericId ||
                        l.EntityId == numericId ||
                        (l.IpAddress != null && l.IpAddress.Contains(search)) ||
                        (l.UserAgent != null && l.UserAgent.Contains(search)) ||
                        (l.PerformedBy != null && (
                            l.PerformedBy.FirstName.Contains(search) ||
                            l.PerformedBy.LastName.Contains(search) ||
                            l.PerformedBy.Email.Contains(search))));
                }
                else
                {
                    query = query.Where(l =>
                        l.Reason.Contains(search) ||
                        (l.IpAddress != null && l.IpAddress.Contains(search)) ||
                        (l.UserAgent != null && l.UserAgent.Contains(search)) ||
                        (l.PerformedBy != null && (
                            l.PerformedBy.FirstName.Contains(search) ||
                            l.PerformedBy.LastName.Contains(search) ||
                            l.PerformedBy.Email.Contains(search))));
                }
            }

            if (request.EntityName.HasValue)
                query = query.Where(l => l.EntityName == request.EntityName.Value);

            if (request.Action.HasValue)
                query = query.Where(l => l.Action == request.Action.Value);

            if (request.IsSelfAction.HasValue)
                query = query.Where(l => l.IsSelfAction == request.IsSelfAction.Value);

            if (request.FromDate.HasValue)
                query = query.Where(l => l.CreatedDate >= request.FromDate.Value);

            if (request.ToDate.HasValue)
            {
                var exclusiveEnd = request.ToDate.Value.Date.AddDays(1);
                query = query.Where(l => l.CreatedDate < exclusiveEnd);
            }

            // كل إحصاءات الملخص تُحسب باستعلام واحد بدل أربع عمليات Count منفصلة.
            // AdminActions تُحسب من نوع الفاعل الحقيقي، وليس من مجرد كون الإجراء غير ذاتي؛
            // لأن إجراء المزوّد ليس إجراءً إداريًا.
            var last24HoursCutoff = SystemClock.UtcNow.AddHours(-24);

            var summary = await query
                .GroupBy(_ => 1)
                .Select(group => new AuditLogSummaryDto
                {
                    TotalCount = group.Count(),
                    AdminActions = group.Count(l =>
                        !l.IsSelfAction &&
                        l.PerformedBy != null &&
                        l.PerformedBy.Type == UserType.Admin),
                    SelfActions = group.Count(l => l.IsSelfAction),
                    Last24Hours = group.Count(l => l.CreatedDate >= last24HoursCutoff),
                    DistinctEntities = group
                        .Select(l => l.EntityName)
                        .Distinct()
                        .Count()
                })
                .FirstOrDefaultAsync(cts)
                ?? new AuditLogSummaryDto();

            var totalCount = summary.TotalCount;

            var items = await query
                .OrderByDescending(l => l.CreatedDate)
                .ThenByDescending(l => l.LogId)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(l => new AuditLogDto
                {
                    LogId = l.LogId,
                    EntityName = l.EntityName,
                    EntityId = l.EntityId,
                    Action = l.Action,
                    Reason = l.Reason,
                    CreatedDate = l.CreatedDate,

                    PerformedById = l.PerformedById,
                    PerformedByFirstName = l.PerformedBy != null ? l.PerformedBy.FirstName : null,
                    PerformedByLastName = l.PerformedBy != null ? l.PerformedBy.LastName : null,
                    PerformedByEmail = l.PerformedBy != null ? l.PerformedBy.Email : null,
                    PerformedByType = l.PerformedBy != null ? l.PerformedBy.Type : null,
                    PerformedByIsActive = l.PerformedBy != null && l.PerformedBy.IsActive,
                    PerformedByIsDeleted = l.PerformedBy != null && l.PerformedBy.IsDeleted,

                    IsSelfAction = l.IsSelfAction,
                    IpAddress = l.IpAddress,
                    UserAgent = l.UserAgent
                })
                .ToListAsync(cts);

            var totalPages = totalCount == 0
                ? 0
                : (int)Math.Ceiling(totalCount / (double)pageSize);

            return new AuditLogPageDto
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages,
                HasPreviousPage = pageNumber > 1,
                HasNextPage = pageNumber < totalPages,
                Summary = summary
            };
        }
    }
}
