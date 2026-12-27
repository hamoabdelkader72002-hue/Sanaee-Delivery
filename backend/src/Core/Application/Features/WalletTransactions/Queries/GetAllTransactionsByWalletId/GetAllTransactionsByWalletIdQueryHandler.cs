using AutoMapper;
using AutoMapper.QueryableExtensions;
using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.WalletTransactions.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.WalletTransactions.Queries.GetAllTransactionsByWalletId
{
    public sealed class GetAllTransactionsByWalletIdQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser) : IRequestHandler<GetAllTransactionsByWalletIdQuery, IReadOnlyList<GetWalletTransactionDto>>
    {
        public async Task<IReadOnlyList<GetWalletTransactionDto>> Handle(GetAllTransactionsByWalletIdQuery request, CancellationToken cts)
        {
            var wallet = await unitOfWork.Repository<Wallet>().GetByIdAsync(request.WalletId, cts);

            if (wallet is null)
                throw new NotFoundException(nameof(Wallet), request.WalletId);

            if (!currentUser.IsInRole(nameof(UserType.Admin)) &&
                wallet.UserId != currentUser.GetRequiredUserId())
                throw new NotFoundException(nameof(Wallet), request.WalletId);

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