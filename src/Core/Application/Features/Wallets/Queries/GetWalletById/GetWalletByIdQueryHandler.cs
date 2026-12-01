using Core.Application.Features.Wallets.Queries.GetWalletById;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using MediatR;
using Core.Application.Features.Wallets.Dtos;
using AutoMapper;


namespace Application.Features.Wallets.Queries.GetWalletById
{
    public sealed class GetWalletByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetWalletByIdQuery, WalletDto>
    {
        public async Task<WalletDto> Handle(GetWalletByIdQuery request, CancellationToken cts)
        {
            var user = await unitOfWork.Repository<User>().GetByIdAsync(request.UserId, cts);

            if(user is null)
                throw new NotFoundException(nameof(User), request.UserId);

            var wallet = await unitOfWork.Repository<Wallet>().GetByIdAsync(request.WalletId, cts);

            if (wallet is null || request.UserId != wallet.UserId || !wallet.IsActive)
                throw new NotFoundException(nameof(Wallet), request.WalletId);

            return mapper.Map<WalletDto>(wallet);
        }
    }
}
