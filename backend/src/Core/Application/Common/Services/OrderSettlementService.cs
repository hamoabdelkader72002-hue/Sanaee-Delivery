using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Common;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Common.Services
{
    /// <summary>
    /// تسوية أرباح المزوّد وعمولة المنصة عند نجاح دفعة طلب، وعكسها عند الاسترداد.
    /// </summary>
    public class OrderSettlementService(IUnitOfWork unitOfWork)
    {
        /// <summary>إيداع صافي أرباح المزوّد (بعد العمولة) وخصم عمولة المنصة.</summary>
        public async Task SettleAsync(Payment payment, CancellationToken cts)
        {
            if (payment.Type != PaymentType.OrderPayment || payment.OrderId is null)
                return;

            if (payment.Status != PaymentStatus.Success || payment.SettledAt is not null)
                return;

            var order = await unitOfWork.Repository<Order>().GetByIdAsync(payment.OrderId.Value, cts)
                        ?? throw new NotFoundException(nameof(Order), payment.OrderId.Value);

            var provider = await GetOrderProviderAsync(order, cts);

            var wallet = await GetOrCreateWalletAsync(provider.UserId, cts);
            var commission = PlatformPolicy.CommissionFor(payment.Amount);
            var providerShare = Money.Round(payment.Amount - commission);
            var commissionPercent = (PlatformPolicy.CommissionRate * 100m).ToString("0.##");

            // التسوية مسموحة حتى لو كانت محفظة المزوّد مجمّدة، لأن المال تم تحصيله فعليًا.
            wallet.CreditEarning(payment.Amount);

            await unitOfWork.Repository<WalletTransaction>().AddAsync(
                new WalletTransaction(
                    payment.Amount,
                    TransactionType.OrderEarning,
                    $"قيمة تحصيل الطلب #{order.Id} قبل خصم عمولة المنصة",
                    wallet,
                    order.Id),
                cts);

            // الدفع النقدي: الفني قبض المبلغ من العميل، لذلك نسجل عهدة نقدية تعكس
            // القيد الدائن كامل المبلغ. الصافي على المحفظة يصبح سالب العمولة فقط.
            if (payment.Method == PaymentMethod.Cash)
            {
                wallet.WithdrawForPlatform(payment.Amount);

                await unitOfWork.Repository<WalletTransaction>().AddAsync(
                    new WalletTransaction(
                        payment.Amount,
                        TransactionType.CashCollectedByProvider,
                        $"عهدة نقدية للفني عن الطلب #{order.Id}",
                        wallet,
                        order.Id),
                    cts);
            }

            if (commission > 0)
            {
                wallet.WithdrawForPlatform(commission);

                await unitOfWork.Repository<WalletTransaction>().AddAsync(
                    new WalletTransaction(
                        commission,
                        TransactionType.PlatformCommission,
                        $"عمولة المنصة {commissionPercent}% على الطلب #{order.Id}",
                        wallet,
                        order.Id),
                    cts);
            }

            payment.MarkSettled(
                commissionRate: PlatformPolicy.CommissionRate,
                commissionAmount: commission,
                providerShareAmount: providerShare);
        }

        /// <summary>
        /// يعكس تسوية الدفعة: يسترجع حصة المزوّد من محفظته.
        /// عند الاسترداد التلقائي بسبب إلغاء الطلب نسمح بالخصم حتى لو أصبح الرصيد سالباً
        /// أو كانت المحفظة مجمّدة، لأن المزوّد أصبح مديناً للمنصة ولا يجوز تعطيل استرداد العميل.
        /// </summary>
        public async Task ReverseSettlementAsync(
            Payment payment,
            CancellationToken cts,
            bool allowNegativeProviderBalance = false)
        {
            if (payment.SettledAt is null || payment.Type != PaymentType.OrderPayment || payment.OrderId is null)
                return;

            var order = await unitOfWork.Repository<Order>().GetByIdAsync(payment.OrderId.Value, cts)
                        ?? throw new NotFoundException(nameof(Order), payment.OrderId.Value);

            var provider = await GetOrderProviderAsync(order, cts);

            var wallet = await unitOfWork.Repository<Wallet>().GetQueryable()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(w => w.UserId == provider.UserId, cts)
                ?? throw new DomainException("لا توجد محفظة للمزوّد لاسترجاع الأرباح منها.");

            var providerShare = Money.Round(
                payment.ProviderShareAmount
                ?? PlatformPolicy.ProviderShareFor(payment.Amount));

            var commission = Money.Round(
                payment.CommissionAmount
                ?? PlatformPolicy.CommissionFor(payment.Amount));

            if (allowNegativeProviderBalance)
            {
                // خصم إجباري: قد يصبح رصيد المزوّد سالباً، لكن العميل يسترد حقه كاملاً.
                wallet.WithdrawForPlatform(providerShare);
            }
            else
            {
                if (wallet.Balance < providerShare)
                    throw new DomainException(
                        "لا يمكن إتمام الاسترداد: رصيد محفظة المزوّد لا يكفي لاسترجاع الأرباح. يرجى تسوية رصيد المزوّد أولاً.");

                try
                {
                    wallet.Withdraw(providerShare);
                }
                catch (InvalidOperationException ex)
                {
                    throw new DomainException($"تعذّر استرجاع أرباح المزوّد: {ex.Message}");
                }
            }

            await unitOfWork.Repository<WalletTransaction>().AddAsync(
                new WalletTransaction(
                    providerShare,
                    TransactionType.OrderEarningReversal,
                    $"استرجاع أرباح الطلب #{order.Id} بعد استرداد الدفعة",
                    wallet.WalletId,
                    order.Id),
                cts);

            // قيد محاسبي غير نقدي: يعكس عمولة المنصة في التقارير دون تغيير رصيد المزوّد،
            // لأن المزوّد لم يستلم العمولة أصلًا (استلم صافي حصته فقط).
            if (commission > 0)
            {
                await unitOfWork.Repository<WalletTransaction>().AddAsync(
                    new WalletTransaction(
                        commission,
                        TransactionType.PlatformCommissionReversal,
                        $"عكس عمولة المنصة على الطلب #{order.Id} بعد استرداد الدفعة",
                        wallet.WalletId,
                        order.Id),
                    cts);
            }
        }

        private async Task<Provider> GetOrderProviderAsync(Order order, CancellationToken cts)
        {
            if (order.AcceptedOfferId is null)
                throw new DomainException("لا يمكن تسوية الدفعة: الطلب لا يحتوي على عرض مقبول.");

            var offer = await unitOfWork.Repository<Offer>().GetByIdAsync(order.AcceptedOfferId.Value, cts)
                        ?? throw new NotFoundException(nameof(Offer), order.AcceptedOfferId.Value);

            return await unitOfWork.Repository<Provider>().GetByIdAsync(offer.ProviderId, cts)
                   ?? throw new NotFoundException(nameof(Provider), offer.ProviderId);
        }

        private async Task<Wallet> GetOrCreateWalletAsync(int userId, CancellationToken cts)
        {
            var wallet = await unitOfWork.Repository<Wallet>().GetQueryable()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(w => w.UserId == userId, cts);

            if (wallet is not null)
                return wallet;

            wallet = new Wallet(userId);
            await unitOfWork.Repository<Wallet>().AddAsync(wallet, cts);

            // لا نحفظ هنا: الحفظ الجزئي داخل معاملة قائمة قد يترك بيانات نصف مكتملة.
            // WalletTransaction الجديد يقبل كائن المحفظة، وEF سيحفظ المحفظة ثم معاملاتها
            // معًا عند CompleteAsync في نهاية العملية.
            return wallet;
        }
    }
}
