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
    public sealed class AdjustWalletBalanceCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditContext? auditContext = null)
        : IRequestHandler<AdjustWalletBalanceCommand, decimal>
    {
        public async Task<decimal> Handle(AdjustWalletBalanceCommand request, CancellationToken cts)
        {
            if (!currentUser.IsInRole(nameof(UserType.Admin)))
                throw new ForbiddenAccessException("لا تملك الصلاحية لتنفيذ هذه العملية.");

            // IgnoreQueryFilters: يسمح للإدارة بتعديل رصيد محفظة موقوفة أيضًا.
            var wallet = await unitOfWork.Repository<Wallet>()
                                        .GetQueryable()
                                        .IgnoreQueryFilters()
                                        .FirstOrDefaultAsync(w => w.WalletId == request.WalletId, cts);

            if (wallet is null)
                throw new NotFoundException(nameof(Wallet), request.WalletId);

            var admin = await unitOfWork.Repository<User>().GetByIdAsync(request.AdminId, cts);

            if (admin is null)
                throw new NotFoundException(nameof(User), request.AdminId);

            try
            {
                // التعديل الإداري مسموح للمحفظة الموقوفة، لكنه لا يسمح برصيد سالب.
                wallet.AdjustForAdmin(request.IsDeposit ? request.Amount : -request.Amount);
            }
            catch (InvalidOperationException ex)
            {
                throw new BadRequestException(ex.Message);
            }

            var description = request.IsDeposit
                ? "إيداع إداري من لوحة التحكم"
                : "خصم إداري من لوحة التحكم";

            description += $" (#{request.AdminId})";

            if (!string.IsNullOrWhiteSpace(request.Note))
                description += " — " + request.Note.Trim();

            var transaction = new WalletTransaction(
                request.Amount,
                TransactionType.AdminAdjustment,
                description,
                wallet.WalletId);

            wallet.WalletTransactions.Add(transaction);

            var log = new AuditLog
            {
                EntityName = EntityName.Wallet,
                EntityId = wallet.WalletId,
                Action = ActionType.AdminWalletAdjustment,
                Reason = description,
                PerformedById = request.AdminId,
                IsSelfAction = false,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);

            try
            {
                await unitOfWork.CompleteAsync(cts);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("تعارضت العملية مع عملية أخرى على المحفظة. أعد المحاولة.");
            }

            return wallet.Balance;
        }
    }
}
