using Core.Application.Features.WalletTransactions.Dtos;
using MediatR;

namespace Core.Application.Features.WalletTransactions.Queries.GetTransactionById
{
    public sealed record GetTransactionByIdQuery(int TransactionId) : IRequest<GetWalletTransactionDto>;
}
