using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Application.Common.Contracts;

namespace Core.Application.Features.Wallets.Commands.AdminWalletOperations
{
    public sealed class ChangeWalletStatusCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditContext? auditContext = null)
        : IRequestHandler<ChangeWalletStatusCommand>
    {
        public async Task Handle(ChangeWalletStatusCommand request, CancellationToken cts)
        {
            if (!currentUser.IsInRole(nameof(UserType.Admin)))
                throw new ForbiddenAccessException("لا تملك الصلاحية لتنفيذ هذه العملية.");

            // IgnoreQueryFilters: المحفظة الموقوفة لا يراها الفلتر العام، وهذه العملية مخصّصة لتفعيلها.
            var wallet = await unitOfWork.Repository<Wallet>()
                                        .GetQueryable()
                                        .IgnoreQueryFilters()
                                        .FirstOrDefaultAsync(w => w.WalletId == request.WalletId, cts);

            if (wallet is null)
                throw new NotFoundException(nameof(Wallet), request.WalletId);

            var actorId = await AuditActorResolver.ResolveRequiredAsync(
                unitOfWork,
                request.AdminId,
                auditContext,
                cts,
                "معرّف الإدارة (AdminId) مطلوب لتغيير حالة المحفظة.");

            if (request.Activate)
                wallet.Unfreeze();
            else
                wallet.Freeze();

            var log = new AuditLog
            {
                EntityName = EntityName.Wallet,
                EntityId = wallet.WalletId,
                Action = request.Activate ? ActionType.Activate : ActionType.DeActivate,
                Reason = request.Activate
                    ? "إعادة تفعيل المحفظة بواسطة الإدارة"
                    : "تجميد المحفظة بواسطة الإدارة",
                CreatedDate = SystemClock.UtcNow,
                PerformedById = actorId,
                IsSelfAction = false,
                IpAddress = request.IpAddress,
                UserAgent = request.UserAgent
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);
            await unitOfWork.CompleteAsync(cts);
        }
    }
}
