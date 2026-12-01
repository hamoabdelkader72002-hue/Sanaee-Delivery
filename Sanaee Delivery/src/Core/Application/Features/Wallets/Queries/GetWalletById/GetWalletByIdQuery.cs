

using Core.Application.Features.Wallets.Dtos;
using MediatR;

namespace Core.Application.Features.Wallets.Queries.GetWalletById
{
    public sealed record GetWalletByIdQuery(int WalletId, int UserId) : IRequest<WalletDto>;
    
}
