
using Core.Application.Features.Wallets.Dtos;
using MediatR;

namespace Core.Application.Features.Wallets.Commands.Deposit
{
    public sealed record DepositCommand(WalleTransactiontDto dto, int UserID) : IRequest;
    
}
