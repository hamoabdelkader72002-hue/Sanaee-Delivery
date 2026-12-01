using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Extentions;
using Core.Application.Common.Models;
using Core.Application.Features.WalletTransactions.Dtos;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.WalletTransactions.Queries.GetAllWalletTransactionsByAdmin
{
    public class GetAllWalletTransactionsByAdminQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetAllWalletTransactionsByAdminQuery, PagedResult<GetWalletTransactionDto>>
    {
        public async Task<PagedResult<GetWalletTransactionDto>> Handle(GetAllWalletTransactionsByAdminQuery request, CancellationToken cts)
        {
            // 1. بناء الـ IQueryable الأساسي بدون تنفيذ الاستعلام بعد
            var query = unitOfWork.Repository<WalletTransaction>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()
                .AsNoTracking();

            // 2. فلترة الحركة المالية حسب النوع والفترة الزمنية.
            if (request.Type is not null)
                query = query.Where(t => t.Type == request.Type);

            if (request.FromDate is not null)
                query = query.Where(t => t.CreatedAt >= request.FromDate.Value.Date);

            if (request.ToDate is not null)
                query = query.Where(t => t.CreatedAt < request.ToDate.Value.Date.AddDays(1));

            // 3. الترتيب (ضروري جداً لضمان دقة الـ Pagination)
            query = query.OrderByDescending(c => c.CreatedAt)
                         .ThenByDescending(c => c.TransactionId);

            // 4. إسقاط البيانات إلى DTO وتطبيق التصفيم في قاعدة البيانات
            var pagedResult = await query
                .Select(c => new GetWalletTransactionDto
                {
                    TransactionId = c.TransactionId,
                    Amount = c.Amount,
                    Description = c.Description,
                    WalletId = c.WalletId,
                    Type = c.Type,
                    CreatedAt = c.CreatedAt,
                    OrderId = c.OrderId
                })
                .ToPagedListAsync(request.PageNumber, request.PageSize, cts);

            return pagedResult;
        }
    }
}
