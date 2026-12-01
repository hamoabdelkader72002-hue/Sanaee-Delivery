using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.WalletTransactions.Dtos;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.WalletTransactions.Queries.GetAllTransactionsByWalletId
{
    public sealed class GetAllTransactionsByWalletIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetAllTransactionsByWalletIdQuery, IReadOnlyList<GetWalletTransactionDto>>
    {
        public async Task<IReadOnlyList<GetWalletTransactionDto>> Handle(GetAllTransactionsByWalletIdQuery request, CancellationToken cts)
        {
            var query = unitOfWork.Repository<WalletTransaction>()
                .GetQueryableAsNoTracking()
                .AsNoTracking()
                .Where(wt => wt.WalletId == request.WalletId);

            if (request.Type is not null)
                query = query.Where(wt => wt.Type == request.Type);

            if (request.FromDate is not null)
                query = query.Where(wt => wt.CreatedAt >= request.FromDate.Value.Date);

            if (request.ToDate is not null)
                query = query.Where(wt => wt.CreatedAt < request.ToDate.Value.Date.AddDays(1));

            var walletTransactions = await query
                .OrderByDescending(wt => wt.CreatedAt)
                .ThenByDescending(wt => wt.TransactionId)
                .ProjectTo<GetWalletTransactionDto>(mapper.ConfigurationProvider)
                .ToListAsync(cts);

            return walletTransactions;
        }
    }
}
