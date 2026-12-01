using Core.Domain.Common;
using Core.Domain.Time;


namespace Core.Domain.Entities
{
    public class Wallet
    {
        public int WalletId { get; private set; }
        public decimal Balance { get; private set; }
        public bool IsActive { get; private set; } = true;
        public byte[] RowVersion { get; private set; } = null!;
        public DateTime CreatedAt { get; private set; } = SystemClock.UtcNow;
        public DateTime? UpdatedAt { get; private set; }
        public int TransactionCount => WalletTransactions.Count;

        // Relationships
        public int UserId { get; private set; }
        public User User { get; private set; } = null!;

        public ICollection<WalletTransaction> WalletTransactions { get; private set; } = new List<WalletTransaction>();

        public Wallet() { }

        // Constructor للإنشاء
        public Wallet(int userId)
        {
            UserId = userId;
            Balance = 0;
            IsActive = true;
            CreatedAt = SystemClock.UtcNow;
        }

        // Domain Logic Methods (تضمن ثبات قاعدة البيانات)
        public void Deposit(decimal amount)
        {
            amount = NormalizePositiveAmount(amount);

            if (!IsActive)
                throw new InvalidOperationException("المحفظة موقوفة حاليًا ولا يمكن إجراء عمليات عليها.");

            Balance = Money.Round(Balance + amount);
            UpdatedAt = SystemClock.UtcNow;
        }

        public void Withdraw(decimal amount)
        {
            amount = NormalizePositiveAmount(amount);

            if (!IsActive)
                throw new InvalidOperationException("المحفظة موقوفة حاليًا ولا يمكن إجراء عمليات عليها.");

            if (Balance < amount)
                throw new InvalidOperationException("رصيد المحفظة غير كافٍ لإتمام العملية.");

            Balance = Money.Round(Balance - amount);
            UpdatedAt = SystemClock.UtcNow;
        }

        /// <summary>
        /// تعديل إداري مباشر (إيداع أو خصم) يُسمح به حتى لو كانت المحفظة موقوفة،
        /// لأن الإدارة قد تحتاج لتصحيح الرصيد أثناء المراجعة أو التعليق.
        /// لا يسمح بأن يصبح الرصيد سالبًا؛ للخصم الإجباري استخدم WithdrawForPlatform.
        /// </summary>
        public void AdjustForAdmin(decimal amount)
        {
            amount = Money.Round(amount);

            if (amount == 0)
                throw new InvalidOperationException("قيمة التعديل يجب ألا تكون صفرًا.");

            if (Balance + amount < 0)
                throw new InvalidOperationException("رصيد المحفظة غير كافٍ لإتمام العملية.");

            Balance = Money.Round(Balance + amount);
            UpdatedAt = SystemClock.UtcNow;
        }

        /// <summary>
        /// خصم إجباري تُنفّذه المنصة لاسترجاع مبلغ من محفظة المزوّد (مثلاً عند استرداد دفعة).
        /// يسمح بأن يصبح الرصيد سالباً لأن المزوّد مدين للمنصة، ويعمل حتى لو كانت المحفظة مجمّدة.
        /// </summary>
        public void WithdrawForPlatform(decimal amount)
        {
            amount = NormalizePositiveAmount(amount);

            Balance = Money.Round(Balance - amount);
            UpdatedAt = SystemClock.UtcNow;
        }

        /// <summary>
        /// إضافة مبلغ استرداد إلى المحفظة حتى لو كانت مجمّدة؛
        /// لأن تجميد المحفظة لا يعني مصادرة حق العميل في استرداد أمواله.
        /// </summary>
        public void CreditRefund(decimal amount)
        {
            amount = NormalizePositiveAmount(amount);

            Balance = Money.Round(Balance + amount);
            UpdatedAt = SystemClock.UtcNow;
        }

        /// <summary>
        /// إضافة شحن مؤكد من بوابة دفع خارجية.
        /// نسمح بها حتى لو كانت المحفظة مجمّدة، لأن المبلغ أصبح ملكًا للعميل
        /// ولا يجوز أن يضيع بسبب تجميد الحساب؛ لكنه لا يستطيع استخدامه حتى يُفك التجميد.
        /// </summary>
        public void CreditTopUp(decimal amount)
        {
            amount = NormalizePositiveAmount(amount);

            Balance = Money.Round(Balance + amount);
            UpdatedAt = SystemClock.UtcNow;
        }

        /// <summary>
        /// إضافة أرباح/تسوية إلى محفظة المزوّد حتى لو كانت مجمّدة؛
        /// لأن تجميد المحفظة لا يمنع تسوية دفعة نقدية تم تحصيلها فعليًا.
        /// </summary>
        public void CreditEarning(decimal amount)
        {
            amount = NormalizePositiveAmount(amount);

            Balance = Money.Round(Balance + amount);
            UpdatedAt = SystemClock.UtcNow;
        }

        public void Freeze()
        {
            // check if it is already Deactivated
            if (!IsActive) return;

            IsActive = false;
            UpdatedAt = SystemClock.UtcNow;
        }
        public void Unfreeze()
        {
            // check if it is already Activated
            if (IsActive) return;

            IsActive = true;
            UpdatedAt = SystemClock.UtcNow;
        }

        private static decimal NormalizePositiveAmount(decimal amount)
        {
            amount = Money.Round(amount);

            if (amount <= 0)
                throw new InvalidOperationException("قيمة العملية يجب أن تكون أكبر من صفر.");

            return amount;
        }
    }
}
