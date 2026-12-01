

using MediatR;

namespace Core.Application.Features.Wallets.Commands.CreateWallet
{
    public sealed record CreateWalletCommand(int UserId) : IRequest<int>;
    
}
