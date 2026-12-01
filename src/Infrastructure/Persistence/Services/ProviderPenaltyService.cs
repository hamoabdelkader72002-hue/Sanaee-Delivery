using Core.Domain.Time;
using System.Globalization;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Persistence.Services
{
    /// <summary>
    /// عقوبة إلغاء المزوّد: تُسجّل دائمًا في AuditLog، ويُخصم مبلغ اختياري
    /// من محفظة المزوّد إذا تم ضبط ProviderPenalties:CancellationFee.
    /// الافتراضي 0 = تسجيل العقوبة فقط دون حركة مالية.
    /// </summary>
    public sealed class ProviderPenaltyService(
        IUnitOfWork unitOfWork,
        IConfiguration configuration,
        IAuditContext? auditContext = null) : IProviderPenaltyService
    {
        private const int MaxReasonLength = 500;

        public async Task ApplyPenaltyForCancellationAsync(
            int ProviderId,
            int OrderId,
            int ReasonId,
            CancellationToken cts = default)
        {
            // Outbox قد يعيد نشر الحدث؛ لا نطبّق العقوبة مرتين لنفس الطلب.
            var alreadyApplied = await unitOfWork.Repository<AuditLog>()
                .GetQueryable()
                .AsNoTracking()
                .AnyAsync(log =>
                    log.EntityName == EntityName.ProviderPenalty &&
                    log.EntityId == OrderId,
                    cts);

            if (alreadyApplied)
                return;

            var provider = await unitOfWork.Repository<Provider>()
                .GetQueryable()
                .FirstOrDefaultAsync(p => p.ProviderId == ProviderId, cts);

            if (provider is null)
                return;

            var fee = GetCancellationFee();
            var description = $"إلغاء المزوّد للطلب #{OrderId} - سبب الإلغاء #{ReasonId}";

            if (fee > 0)
            {
                var wallet = await unitOfWork.Repository<Wallet>()
                    .GetQueryable()
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(w => w.UserId == provider.UserId, cts);

                if (wallet is null)
                {
                    wallet = new Wallet(provider.UserId);
                    await unitOfWork.Repository<Wallet>().AddAsync(wallet, cts);
                    await unitOfWork.CompleteAsync(cts);
                }

                // الغرامة تُنفّذ حتى لو أصبح الرصيد سالبًا؛ لأنها ليست عملية شراء.
                wallet.WithdrawForPlatform(fee);

                await unitOfWork.Repository<WalletTransaction>().AddAsync(
                    new WalletTransaction(
                        fee,
                        TransactionType.ProviderPenalty,
                        description,
                        wallet.WalletId,
                        OrderId),
                    cts);

                description = $"{description} - خصم {fee.ToString("0.##", CultureInfo.InvariantCulture)}";
            }

            var log = new AuditLog
            {
                EntityName = EntityName.ProviderPenalty,
                EntityId = OrderId,
                Action = ActionType.ProviderPenalized,
                Reason = Truncate(description, MaxReasonLength),
                PerformedById = provider.UserId,
                IsSelfAction = true,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);
            await unitOfWork.CompleteAsync(cts);
        }

        private decimal GetCancellationFee()
        {
            var raw = configuration["ProviderPenalties:CancellationFee"];

            return decimal.TryParse(
                       raw,
                       NumberStyles.Number,
                       CultureInfo.InvariantCulture,
                       out var fee) &&
                   fee > 0
                ? fee
                : 0m;
        }

        private static string Truncate(string value, int maxLength)
            => value.Length <= maxLength ? value : value[..maxLength];
    }
}
