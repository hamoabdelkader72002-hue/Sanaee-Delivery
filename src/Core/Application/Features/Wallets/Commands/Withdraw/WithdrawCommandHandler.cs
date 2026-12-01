

using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Errors;
using Core.Application.Common.Exceptions;
using Core.Application.Resources;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Wallets.Commands.Withdraw
{
    public sealed class WithdrawCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<WithdrawCommand>
    {
        public async Task Handle(WithdrawCommand request, CancellationToken cts)
        {
            var wallet = await unitOfWork.Repository<Wallet>().GetByIdAsync(request.dto.WalletId, cts);

            if (wallet is null || request.UserId != wallet.UserId)
                throw new NotFoundException(nameof(Wallet), request.dto.WalletId);

            wallet.Withdraw(request.dto.Amount);

            var transaction = new WalletTransaction
            (
                request.dto.Amount,
                TransactionType.Withdrawal,
                $"سحب من المحفظة #{request.dto.WalletId}",
                request.dto.WalletId
            );

            wallet.WalletTransactions.Add(transaction);

            try
            {
                await unitOfWork.CompleteAsync(cts);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException(
                    ErrorMessages.WalletOperationConflict,
                    ErrorCodes.WalletOperationConflict);
            }
        }
    }
}
