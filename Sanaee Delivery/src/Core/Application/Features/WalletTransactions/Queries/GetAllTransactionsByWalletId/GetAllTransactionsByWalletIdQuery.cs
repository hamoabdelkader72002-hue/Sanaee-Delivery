using Core.Application.Features.WalletTransactions.Dtos;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.WalletTransactions.Queries.GetAllTransactionsByWalletId
{
    public sealed record GetAllTransactionsByWalletIdQuery(
        int WalletId,
        TransactionType? Type = null,
        DateTime? FromDate = null,
        DateTime? ToDate = null) : IRequest<IReadOnlyList<GetWalletTransactionDto>>
    {
    }
}
