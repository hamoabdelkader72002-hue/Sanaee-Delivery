using Core.Application.Features.Wallets.Queries.GetWalletById;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using MediatR;
using Core.Application.Features.Wallets.Dtos;
using AutoMapper;
using Application.Common.Contracts;
using Core.Domain.Enums;


namespace Application.Features.Wallets.Queries.GetWalletById
{
    public sealed class GetWalletByIdQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser
    ) : IRequestHandler<GetWalletByIdQuery, WalletDto>
    {
        public async Task<WalletDto> Handle(GetWalletByIdQuery request, CancellationToken cts)
        {
            var targetUserId = currentUser.IsInRole(nameof(UserType.Admin))
                ? request.UserId
                : currentUser.GetRequiredUserId();

            bool isAdmin = currentUser.IsInRole(nameof(UserType.Admin));

            if (!isAdmin && targetUserId != currentUser.GetRequiredUserId())
                throw new ForbiddenAccessException("لا تملك صلاحية الوصول لهذا العنصر.");

            var user = await unitOfWork.Repository<User>().GetByIdAsync(targetUserId, cts);

            if(user is null)
                throw new NotFoundException(nameof(User), targetUserId);

            var wallet = await unitOfWork.Repository<Wallet>().GetByIdAsync(request.WalletId, cts);

            if (wallet is null || targetUserId != wallet.UserId || !wallet.IsActive)
                throw new NotFoundException(nameof(Wallet), request.WalletId);

            return mapper.Map<WalletDto>(wallet);
        }
    }
}
