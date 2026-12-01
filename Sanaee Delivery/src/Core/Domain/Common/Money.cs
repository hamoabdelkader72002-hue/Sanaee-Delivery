using System.Globalization;

namespace Core.Domain.Common
{
    /// <summary>
    /// قيمة نقدية موحّدة. تُقرّب كل المبالغ إلى خانتين عشريتين باستخدام
    /// MidpointRounding.AwayFromZero حتى لا تختلف نتائج الحسابات بين الطبقات.
    /// هذا النوع لا يُخزّن في قاعدة البيانات مباشرة، بل يُستخدم كمرجع للتقريب
    /// إلى أن يتم تحويل خصائص المبالغ إلى Value Object كامل لاحقًا.
    /// </summary>
    public readonly record struct Money
    {
        public const int DecimalPlaces = 2;

        public decimal Amount { get; }

        public Money(decimal amount)
            => Amount = Round(amount);

        public static Money From(decimal amount)
            => new(amount);

        public static decimal Round(decimal amount)
            => Math.Round(amount, DecimalPlaces, MidpointRounding.AwayFromZero);

        public static implicit operator decimal(Money money)
            => money.Amount;

        public static explicit operator Money(decimal amount)
            => new(amount);

        public override string ToString()
            => Amount.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
