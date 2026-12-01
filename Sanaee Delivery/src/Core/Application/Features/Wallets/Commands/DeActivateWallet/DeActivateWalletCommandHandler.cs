using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Wallets.Commands.DeActivateWallet
{
    public sealed class DeActivateWalletCommandHandler(
        IUnitOfWork unitOfWork,
        IAuditContext? auditContext = null) : IRequestHandler<DeActivateWalletCommand>
    {
        public async Task Handle(DeActivateWalletCommand request, CancellationToken cts)
        {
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
