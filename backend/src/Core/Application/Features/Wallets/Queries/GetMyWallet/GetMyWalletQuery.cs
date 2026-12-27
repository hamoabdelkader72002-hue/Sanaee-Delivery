using AutoMapper;
using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Wallets.Dtos;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Wallets.Queries.GetMyWallet
{
    public sealed record GetMyWalletQuery : IRequest<WalletDto>;

    public sealed class GetMyWalletQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser) : IRequestHandler<GetMyWalletQuery, WalletDto>
    {
        public async Task<WalletDto> Handle(GetMyWalletQuery request, CancellationToken cts)
        {
            var userId = currentUser.GetRequiredUserId();

            var wallet = await unitOfWork.Repository<Wallet>()
                .GetQueryable()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(w => w.UserId == userId, cts)
                ?? throw new NotFoundException(nameof(Wallet), userId);

            return mapper.Map<WalletDto>(wallet);
        }
    }
}