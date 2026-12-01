using Core.Domain.Common;
using Core.Domain.Time;
using Core.Domain.Enums;
using Core.Domain.Exceptions;

namespace Core.Domain.Entities
{
    public class WalletTransaction
    {
        public int TransactionId { get; private set; }
        public decimal Amount { get; private set; }
        public TransactionType Type { get; private set; }
        public string Description { get; private set; } = string.Empty;
        public DateTime CreatedAt { get; private set; } = SystemClock.UtcNow;


        public int WalletId { get; private set; }
        public Wallet Wallet { get; private set; } = null!;


        public int? OrderId { get; private set; }
        public Order? Order { get; private set; }


        // Constructor فارغ خاص بـ EF Core
        protected WalletTransaction() { }

        // Constructor لإنشاء المعاملة المالية بشكل آمن
        public WalletTransaction(decimal amount, TransactionType type, string description, int walletId, int? orderId = null)
        {
            amount = Money.Round(amount);

            if (amount <= 0)
                throw new DomainException("قيمة المعاملة المالية يجب أن تكون أكبر من الصفر.");

            Amount = amount;
            Type = type;
            Description = description;
            WalletId = walletId;
            OrderId = orderId;
        }

        /// <summary>
        /// Constructor يستخدم كائن المحفظة نفسه بدل معرّفها، حتى يمكن حفظ محفظة جديدة
        /// ومعاملاتها في عملية SaveChanges واحدة دون حفظ جزئي في منتصف العملية.
        /// </summary>
        public WalletTransaction(
            decimal amount,
            TransactionType type,
            string description,
            Wallet wallet,
            int? orderId = null)
            : this(
                amount,
                type,
                description,
                (wallet ?? throw new ArgumentNullException(nameof(wallet))).WalletId,
                orderId)
        {
            Wallet = wallet;
        }
    }
}
