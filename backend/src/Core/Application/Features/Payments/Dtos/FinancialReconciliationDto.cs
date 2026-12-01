namespace Core.Application.Features.Payments.Dtos
{
    /// <summary>
    /// ملخص مطابقة مالية للإدارة: المدفوعات والحركات المالية وأرصدة المحافظ،
    /// مع إظهار أرصدة المزوّدين السالبة الناتجة عن استرداد تجاوز رصيدهم.
    /// </summary>
    public sealed class FinancialReconciliationDto
    {
        public DateTime GeneratedAt { get; init; }
        public DateTime? FromDate { get; init; }
        public DateTime? ToDate { get; init; }

        // ===== المدفوعات =====
        public int TotalPayments { get; init; }
        public decimal TotalPaymentAmount { get; init; }
        public int PendingPayments { get; init; }
        public decimal PendingPaymentAmount { get; init; }
        public int SuccessfulPayments { get; init; }
        public decimal SuccessfulPaymentAmount { get; init; }
        public int FailedPayments { get; init; }
        public decimal FailedPaymentAmount { get; init; }
        public int RefundedPayments { get; init; }
        public decimal RefundedPaymentAmount { get; init; }
        public int DisputedPayments { get; init; }
        public decimal DisputedPaymentAmount { get; init; }
        public int UnsettledSuccessfulPayments { get; init; }
        public decimal UnsettledSuccessfulAmount { get; init; }

        // ===== حركات المحافظ =====
        public decimal WalletDeposits { get; init; }
        public decimal WalletWithdrawals { get; init; }
        public decimal WalletRefunds { get; init; }
        public decimal WalletOrderPayments { get; init; }
        public decimal GrossProviderEarnings { get; init; }
        public decimal ProviderEarningsReversed { get; init; }
        public decimal CashCollectedByProvider { get; init; }
        public decimal PlatformCommission { get; init; }
        public decimal PlatformCommissionReversed { get; init; }
        public decimal NetProviderEarnings { get; init; }
        public decimal AdminAdjustments { get; init; }
        public decimal ProviderPenalties { get; init; }

        // ===== حالة المحافظ الحالية =====
        public int TotalWallets { get; init; }
        public decimal TotalWalletBalance { get; init; }
        public int NegativeProviderWallets { get; init; }
        public decimal NegativeProviderBalance { get; init; }

        /// <summary>شرح سياسة الرصيد السالب المطبقة حاليًا.</summary>
        public string NegativeBalancePolicy { get; init; } = string.Empty;
    }
}
