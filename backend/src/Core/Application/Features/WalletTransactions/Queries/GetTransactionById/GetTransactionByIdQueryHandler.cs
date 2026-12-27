using AutoMapper;
using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.WalletTransactions.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.WalletTransactions.Queries.GetTransactionById
{
    public sealed class GetTransactionByIdQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser) : IRequestHandler<GetTransactionByIdQuery, GetWalletTransactionDto>
    {
        public async Task<GetWalletTransactionDto> Handle(GetTransactionByIdQuery request, CancellationToken cts)
        {
            var transaction =
                await unitOfWork.Repository<WalletTransaction>().GetByIdAsync(request.TransactionId, cts);

            if (transaction is null)
                throw new NotFoundException(nameof(WalletTransaction), request.TransactionId);

            if (!currentUser.IsInRole(nameof(UserType.Admin)))
            {
                var wallet = await unitOfWork.Repository<Wallet>().GetByIdAsync(transaction.WalletId, cts);

                if (wallet is null || wallet.UserId != currentUser.GetRequiredUserId())
                    throw new NotFoundException(nameof(WalletTransaction), request.TransactionId);
            }

            return mapper.Map<GetWalletTransactionDto>(transaction);
        }
    }
}