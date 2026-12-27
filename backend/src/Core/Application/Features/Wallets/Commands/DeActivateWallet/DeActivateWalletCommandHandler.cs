using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Application.Common.Contracts;

namespace Core.Application.Features.Wallets.Commands.DeActivateWallet
{
    public sealed class DeActivateWalletCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditContext? auditContext = null) : IRequestHandler<DeActivateWalletCommand>
    {
        public async Task Handle(DeActivateWalletCommand request, CancellationToken cts)
        {
            if (!currentUser.IsInRole(nameof(UserType.Admin)))
                throw new ForbiddenAccessException("لا تملك الصلاحية لتنفيذ هذه العملية.");

            var wallet = await unitOfWork.Repository<Wallet>().GetByIdAsync(request.WalletId, cts);

            if (wallet is null || request.UserId != wallet.UserId)
                throw new NotFoundException(nameof(Wallet), request.WalletId);

            wallet.Freeze();

            var log = new AuditLog
            {
                EntityName = EntityName.Wallet,
                EntityId = wallet.WalletId,
                Action = ActionType.DeActivate,
                Reason = "تعطيل المحفظة بواسطة المستخدم",
                CreatedDate = SystemClock.UtcNow,
                PerformedById = request.UserId,
                IsSelfAction = true,
                IpAddress = request.IpAddress,
                UserAgent = request.UserAgent
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);

            await unitOfWork.CompleteAsync(cts);
        }
    }
}
