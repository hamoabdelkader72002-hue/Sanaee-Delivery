using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.Payments.Dtos;
using Core.Domain.Common;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Payments.Queries.GetFinancialReconciliation
{
    /// <summary>
    /// يبني تقرير مطابقة ماليًا من سجلات المدفوعات وحركات المحافظ.
    /// الفترة الزمنية تُطبّق على تاريخ إنشاء الدفعة/الحركة، بينما أرصدة المحافظ
    /// تمثّل الحالة الحالية وقت تنفيذ التقرير.
    /// </summary>
    public sealed class GetFinancialReconciliationQueryHandler(IUnitOfWork unitOfWork)
        : IRequestHandler<GetFinancialReconciliationQuery, FinancialReconciliationDto>
    {
        public async Task<FinancialReconciliationDto> Handle(
            GetFinancialReconciliationQuery request,
            CancellationToken cts)
        {
            var paymentsQuery = unitOfWork.Repository<Payment>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()
                .AsNoTracking();

            if (request.FromDate is not null)
                paymentsQuery = paymentsQuery.Where(p => p.CreatedAt >= request.FromDate.Value.Date);

            if (request.ToDate is not null)
                paymentsQuery = paymentsQuery.Where(p => p.CreatedAt < request.ToDate.Value.Date.AddDays(1));

            var paymentSummary = await paymentsQuery
                .GroupBy(p => p.Status)
                .Select(group => new PaymentStatusAggregate
                {
                    Status = group.Key,
                    Count = group.Count(),
                    Amount = group.Sum(p => p.Amount)
                })
                .ToListAsync(cts);

            var transactionsQuery = unitOfWork.Repository<WalletTransaction>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()
                .AsNoTracking();

            if (request.FromDate is not null)
                transactionsQuery = transactionsQuery.Where(t => t.CreatedAt >= request.FromDate.Value.Date);

            if (request.ToDate is not null)
                transactionsQuery = transactionsQuery.Where(t => t.CreatedAt < request.ToDate.Value.Date.AddDays(1));

            var transactionSummary = await transactionsQuery
                .GroupBy(t => t.Type)
                .Select(group => new TransactionTypeAggregate
                {
                    Type = group.Key,
                    Amount = group.Sum(t => t.Amount)
                })
                .ToListAsync(cts);

            var walletsQuery = unitOfWork.Repository<Wallet>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()
                .AsNoTracking();

            var totalWallets = await walletsQuery.CountAsync(cts);
            var totalWalletBalance = await walletsQuery
                .Select(w => (decimal?)w.Balance)
                .SumAsync(cts) ?? 0m;

            var negativeWalletsQuery = walletsQuery.Where(w =>
                w.Balance < 0m && w.User.Type == UserType.Provider);
            var negativeProviderWallets = await negativeWalletsQuery.CountAsync(cts);
            var negativeProviderBalance = await negativeWalletsQuery
                .Select(w => (decimal?)w.Balance)
                .SumAsync(cts) ?? 0m;

            var unsettledQuery = paymentsQuery.Where(p =>
                p.Type == PaymentType.OrderPayment &&
                p.Status == PaymentStatus.Success &&
                p.SettledAt == null);

            var unsettledSuccessfulPayments = await unsettledQuery.CountAsync(cts);
            var unsettledSuccessfulAmount = await unsettledQuery
                .Select(p => (decimal?)p.Amount)
                .SumAsync(cts) ?? 0m;

            var totalPayments = paymentSummary.Sum(x => x.Count);
            var totalPaymentAmount = Money.Round(paymentSummary.Sum(x => x.Amount));

            var pending = SumStatus(paymentSummary, PaymentStatus.Pending);
            var successful = SumStatus(paymentSummary, PaymentStatus.Success);
            var failed = SumStatus(paymentSummary, PaymentStatus.Failed);
            var refunded = SumStatus(paymentSummary, PaymentStatus.Refunded);
            var disputed = SumStatus(paymentSummary, PaymentStatus.Disputed);

            var grossProviderEarnings = SumTransaction(transactionSummary, TransactionType.OrderEarning);
            var grossPlatformCommission = SumTransaction(transactionSummary, TransactionType.PlatformCommission);
            var providerEarningsReversed = SumTransaction(transactionSummary, TransactionType.OrderEarningReversal);
            var cashCollectedByProvider = SumTransaction(transactionSummary, TransactionType.CashCollectedByProvider);
            var platformCommissionReversed = SumTransaction(transactionSummary, TransactionType.PlatformCommissionReversal);

            // الدفع النقدي: الفني قبض المبلغ فعليًا، لذلك تُخصم العهدة النقدية من صافي أرباح المحفظة.
            var netProviderEarnings = Money.Round(
                grossProviderEarnings - providerEarningsReversed
                - cashCollectedByProvider
                - (grossPlatformCommission - platformCommissionReversed));

            var netPlatformCommission = Money.Round(
                grossPlatformCommission - platformCommissionReversed);

            var policy = PlatformPolicy.AllowNegativeProviderBalanceOnRefund
                ? "يُسمح برصيد سالب للمزوّد عند الاسترداد؛ يظهر المبلغ السالب كدين مستحق للمنصة ويجب تسويته إداريًا. لا يتعطّل استرداد حق العميل."
                : "لا يُسمح برصيد سالب للمزوّد؛ يفشل الاسترداد إذا كان رصيد المزوّد لا يكفي، ويجب تسوية رصيده أولًا.";

            return new FinancialReconciliationDto
            {
                GeneratedAt = SystemClock.UtcNow,
                FromDate = request.FromDate,
                ToDate = request.ToDate,

                TotalPayments = totalPayments,
                TotalPaymentAmount = totalPaymentAmount,
                PendingPayments = pending.Count,
                PendingPaymentAmount = pending.Amount,
                SuccessfulPayments = successful.Count,
                SuccessfulPaymentAmount = successful.Amount,
                FailedPayments = failed.Count,
                FailedPaymentAmount = failed.Amount,
                RefundedPayments = refunded.Count,
                RefundedPaymentAmount = refunded.Amount,
                DisputedPayments = disputed.Count,
                DisputedPaymentAmount = disputed.Amount,
                UnsettledSuccessfulPayments = unsettledSuccessfulPayments,
                UnsettledSuccessfulAmount = Money.Round(unsettledSuccessfulAmount),

                WalletDeposits = SumTransaction(transactionSummary, TransactionType.Deposit),
                WalletWithdrawals = SumTransaction(transactionSummary, TransactionType.Withdrawal),
                WalletRefunds = SumTransaction(transactionSummary, TransactionType.Refund),
                WalletOrderPayments = SumTransaction(transactionSummary, TransactionType.OrderPayment),
                GrossProviderEarnings = grossProviderEarnings,
                ProviderEarningsReversed = providerEarningsReversed,
                CashCollectedByProvider = cashCollectedByProvider,
                PlatformCommission = netPlatformCommission,
                PlatformCommissionReversed = platformCommissionReversed,
                NetProviderEarnings = netProviderEarnings,
                AdminAdjustments = SumTransaction(transactionSummary, TransactionType.AdminAdjustment),
                ProviderPenalties = SumTransaction(transactionSummary, TransactionType.ProviderPenalty),

                TotalWallets = totalWallets,
                TotalWalletBalance = Money.Round(totalWalletBalance),
                NegativeProviderWallets = negativeProviderWallets,
                NegativeProviderBalance = Money.Round(negativeProviderBalance),
                NegativeBalancePolicy = policy
            };
        }

        private static (int Count, decimal Amount) SumStatus(
            IReadOnlyCollection<PaymentStatusAggregate> summary,
            PaymentStatus status)
        {
            var aggregate = summary.FirstOrDefault(x => x.Status == status);

            return aggregate is null
                ? (0, 0m)
                : (aggregate.Count, Money.Round(aggregate.Amount));
        }

        private static decimal SumTransaction(
            IReadOnlyCollection<TransactionTypeAggregate> summary,
            TransactionType type)
        {
            var amount = summary
                .Where(x => x.Type == type)
                .Sum(x => x.Amount);

            return Money.Round(amount);
        }

        private sealed class PaymentStatusAggregate
        {
            public PaymentStatus Status { get; init; }
            public int Count { get; init; }
            public decimal Amount { get; init; }
        }

        private sealed class TransactionTypeAggregate
        {
            public TransactionType Type { get; init; }
            public decimal Amount { get; init; }
        }
    }
}
