using Core.Application.Common.Models;
using Core.Application.Features.WalletTransactions.Dtos;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.WalletTransactions.Queries.GetAllWalletTransactionsByAdmin
{
    public sealed record GetAllWalletTransactionsByAdminQuery
        (
            int PageNumber = 1,
            int PageSize = 10,
            TransactionType? Type = null,
            DateTime? FromDate = null,
            DateTime? ToDate = null
        ) : IRequest<PagedResult<GetWalletTransactionDto>>
    {
    }
}
