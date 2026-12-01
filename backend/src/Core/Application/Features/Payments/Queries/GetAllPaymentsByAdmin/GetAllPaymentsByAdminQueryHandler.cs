using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.Payments.Dtos;
using Core.Application.Common.Extentions;
using Core.Application.Common.Models;
using Microsoft.EntityFrameworkCore;
using Core.Domain.Entities;
using MediatR;

namespace Core.Application.Features.Payments.Queries.GetAllPaymentsByAdmin
{
    public sealed class GetAllPaymentsByAdminQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetAllPaymentsByAdminQuery, PagedResult<GetPaymentDto>>
    {
        public async Task<PagedResult<GetPaymentDto>> Handle(GetAllPaymentsByAdminQuery request, CancellationToken cts)
        {
            // 1. بناء الـ IQueryable الأساسي بدون تنفيذ الاستعلام بعد
            var query = unitOfWork.Repository<Payment>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()
                .AsNoTracking();

            // 2. الفلاتر المالية: النوع والحالة والفترة الزمنية.
            if (request.Type is not null)
                query = query.Where(p => p.Type == request.Type);

            if (request.Status is not null)
                query = query.Where(p => p.Status == request.Status);

            if (request.FromDate is not null)
                query = query.Where(p => p.CreatedAt >= request.FromDate.Value.Date);

            if (request.ToDate is not null)
                query = query.Where(p => p.CreatedAt < request.ToDate.Value.Date.AddDays(1));

            // 3. الترتيب (ضروري جداً لضمان دقة الـ Pagination)
            query = query.OrderByDescending(c => c.CreatedAt)
                         .ThenByDescending(c => c.PaymentId);

            // 4. إسقاط البيانات إلى DTO وتطبيق التصفيم في قاعدة البيانات
            var pagedResult = await query
                .Select(c => new GetPaymentDto
                {
                    PaymentId = c.PaymentId,
                    Amount = c.Amount,
                    Method = c.Method,
                    Type = c.Type,
                    Status = c.Status,
                    TransactionReference = c.TransactionReference,
                    PaidAt = c.PaidAt,
                    CreatedAt = c.CreatedAt,
                    UserId = c.UserId,
                    FirstName = c.User.FirstName,
                    LastName = c.User.LastName,
                    OrderId = c.OrderId,
                    CashOtpExpiresAt = c.CashOtpExpiresAt,
                    CashOtpAttempts = c.CashOtpAttempts,
                    ExternalPaymentId = c.ExternalPaymentId,
                    ExternalRefundId = c.ExternalRefundId,
                    SettledAt = c.SettledAt,
                    RefundedAt = c.RefundedAt,
                    DisputedAt = c.DisputedAt,
                    DisputeReason = c.DisputeReason,
                    ResolvedAt = c.ResolvedAt,
                    ResolutionNote = c.ResolutionNote
                })
                .ToPagedListAsync(request.PageNumber, request.PageSize, cts);

            return pagedResult;
        }
    }
}
