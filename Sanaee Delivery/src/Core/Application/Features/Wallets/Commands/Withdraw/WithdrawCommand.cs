

using Core.Application.Features.Wallets.Dtos;
using MediatR;

namespace Core.Application.Features.Wallets.Commands.Withdraw
{
    public sealed record WithdrawCommand(WalleTransactiontDto dto, int UserId) : IRequest;

}
