

using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Errors;
using Core.Application.Common.Exceptions;
using Core.Application.Resources;
using Core.Domain.Entities;
using MediatR;

namespace Core.Application.Features.Wallets.Commands.CreateWallet
{
    public sealed class CreateWalletCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<CreateWalletCommand, int>
    {
        public async Task<int> Handle(CreateWalletCommand request, CancellationToken cts)
        {
            var isDefiend = await unitOfWork.WalletRepository.IsDefinedAsync(request.UserId, cts);

            if (isDefiend)
                throw new ConflictException(
                    ErrorMessages.WalletAlreadyExists,
                    ErrorCodes.WalletAlreadyExists);

            var wallet = new Wallet(request.UserId);

            await unitOfWork.Repository<Wallet>().AddAsync(wallet, cts);
            await unitOfWork.CompleteAsync(cts);

            return wallet.WalletId;
        }
    }
}
