using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.Wallets.Dtos;
using Core.Application.Common.Extentions;
using Core.Application.Common.Models;
using Microsoft.EntityFrameworkCore;
using Core.Domain.Entities;
using AutoMapper;
using MediatR;

namespace Core.Application.Features.Wallets.Queries.GetAllWalletsForAdmin
{
    public class GetAllWalletsForAdminQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetAllWalletsForAdminQuery, PagedResult<WalletDto>>
    {
        public async Task<PagedResult<WalletDto>> Handle(GetAllWalletsForAdminQuery request, CancellationToken cts)
        {
            var query = unitOfWork.Repository<Wallet>()
                .GetQueryableAsNoTracking()
                .AsNoTracking()
                .IgnoreQueryFilters();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var search = request.SearchTerm.Trim();

                // البحث النصي لا يفشل عند إدخال قيمة غير رقمية (كان int.Parse يرمي استثناءً).
                _ = int.TryParse(search, out var walletId);

                query = query.Where(c => c.User.FirstName.Contains(search) ||
                                         c.User.LastName.Contains(search) ||
                                         c.User.Email.Contains(search) ||
                                         c.WalletId == walletId);
            }

            // حالة المحفظة ونوع صاحبها وتاريخ إنشائها.
            if (request.IsActive is not null)
                query = query.Where(c => c.IsActive == request.IsActive);

            if (request.UserType is not null)
                query = query.Where(c => c.User.Type == request.UserType);

            if (request.FromDate is not null)
                query = query.Where(c => c.CreatedAt >= request.FromDate.Value.Date);

            if (request.ToDate is not null)
                query = query.Where(c => c.CreatedAt < request.ToDate.Value.Date.AddDays(1));

            query = query.OrderByDescending(c => c.CreatedAt)
                         .ThenByDescending(c => c.WalletId);

            var pagedResult = await query
                .Select(c => new WalletDto
                {
                    WalletId = c.WalletId,
                    Balance = c.Balance,
                    CreatedAt = c.CreatedAt,
                    UpdatedAt = c.UpdatedAt,
                    IsActive = c.IsActive,
                    UserId = c.UserId,
                    FirstName = c.User.FirstName,
                    LastName = c.User.LastName,
                    Email = c.User.Email,
                    TransactionCount = c.WalletTransactions.Count
                })
                .ToPagedListAsync(request.PageNumber, request.PageSize, cts);

            return pagedResult;
        }
    }
}
