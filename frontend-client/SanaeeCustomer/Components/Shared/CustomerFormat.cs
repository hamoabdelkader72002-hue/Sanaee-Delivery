using MudBlazor;
using SanaeeCustomer.Models;

namespace SanaeeCustomer.Components.Shared;

public static class CustomerFormat
{
    public static string OrderStatusLabel(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "بانتظار العروض",
        OrderStatus.OfferAccepted => "تم قبول عرض",
        OrderStatus.InProgress => "قيد التنفيذ",
        OrderStatus.Completed => "مكتمل",
        OrderStatus.Cancelled => "ملغي",
        _ => status.ToString()
    };

    public static Color OrderStatusColor(OrderStatus status) => status switch
    {
        OrderStatus.Pending => Color.Warning,
        OrderStatus.OfferAccepted => Color.Info,
        OrderStatus.InProgress => Color.Primary,
        OrderStatus.Completed => Color.Success,
        OrderStatus.Cancelled => Color.Error,
        _ => Color.Default
    };

    public static string OrderStatusIcon(OrderStatus status) => status switch
    {
        OrderStatus.Pending => Icons.Material.Filled.HourglassTop,
        OrderStatus.OfferAccepted => Icons.Material.Filled.Handshake,
        OrderStatus.InProgress => Icons.Material.Filled.Build,
        OrderStatus.Completed => Icons.Material.Filled.CheckCircle,
        OrderStatus.Cancelled => Icons.Material.Filled.Cancel,
        _ => Icons.Material.Filled.Circle
    };

    public static string OfferStatusLabel(OfferStatus status) => status switch
    {
        OfferStatus.Pending => "بانتظار قرارك",
        OfferStatus.Accepted => "مقبول",
        OfferStatus.Rejected => "مرفوض",
        OfferStatus.Expired => "منتهي",
        OfferStatus.Cancelled => "ملغي",
        _ => status.ToString()
    };

    public static Color OfferStatusColor(OfferStatus status) => status switch
    {
        OfferStatus.Pending => Color.Info,
        OfferStatus.Accepted => Color.Success,
        OfferStatus.Rejected => Color.Error,
        OfferStatus.Expired => Color.Default,
        OfferStatus.Cancelled => Color.Warning,
        _ => Color.Default
    };

    public static string PaymentMethodLabel(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "نقدًا عند التنفيذ",
        PaymentMethod.Wallet => "من المحفظة",
        PaymentMethod.CreditCard => "بطاقة بنكية",
        PaymentMethod.Fawry => "فوري",
        PaymentMethod.VodafoneCash => "فودافون كاش",
        _ => method.ToString()
    };

    public static string PaymentMethodIcon(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => Icons.Material.Filled.Payments,
        PaymentMethod.Wallet => Icons.Material.Filled.AccountBalanceWallet,
        PaymentMethod.CreditCard => Icons.Material.Filled.CreditCard,
        PaymentMethod.Fawry => Icons.Material.Filled.PointOfSale,
        PaymentMethod.VodafoneCash => Icons.Material.Filled.PhoneIphone,
        _ => Icons.Material.Filled.Payment
    };

    public static string TransactionLabel(TransactionType type) => type switch
{
        TransactionType.Deposit => "إيداع",
        TransactionType.Withdrawal => "سحب",
        TransactionType.OrderPayment => "دفع طلب",
        TransactionType.OrderEarning => "أرباح طلب",
        TransactionType.PlatformCommission => "عمولة المنصة",
        TransactionType.Refund => "استرداد",
        TransactionType.AdminAdjustment => "تعديل إداري",
        TransactionType.ProviderPenalty => "غرامة",
        TransactionType.OrderEarningReversal => "عكس أرباح طلب",
        TransactionType.PlatformCommissionReversal => "عكس عمولة",
        TransactionType.TopUpReversal => "عكس تعبئة",
        TransactionType.CashCollectedByProvider => "عهدة نقدية",
        _ => type.ToString()
    };

    public static Color TransactionColor(TransactionType type) => type switch
    {
        TransactionType.Deposit => Color.Success,
        TransactionType.Refund => Color.Success,
        TransactionType.OrderEarning => Color.Success,
        TransactionType.PlatformCommissionReversal => Color.Success,
        TransactionType.Withdrawal => Color.Error,
        TransactionType.OrderPayment => Color.Warning,
        TransactionType.PlatformCommission => Color.Dark,
        TransactionType.ProviderPenalty => Color.Error,
        TransactionType.OrderEarningReversal => Color.Warning,
        TransactionType.TopUpReversal => Color.Error,
        TransactionType.CashCollectedByProvider => Color.Warning,
        _ => Color.Default
    };

    public static bool IsCredit(TransactionType type) => type is
        TransactionType.Deposit or
        TransactionType.OrderEarning or
        TransactionType.Refund or
        TransactionType.PlatformCommissionReversal;

    public static bool IsDebit(TransactionType type) => type is
        TransactionType.Withdrawal or
        TransactionType.OrderPayment or
        TransactionType.PlatformCommission or
        TransactionType.ProviderPenalty or
        TransactionType.OrderEarningReversal or
        TransactionType.TopUpReversal or
        TransactionType.CashCollectedByProvider;

    public static string Money(decimal value) => $"{value:N2} ج.م";

    public static string Stars(double rating)
    {
        var rounded = (int)Math.Round(rating);
        return new string('★', Math.Clamp(rounded, 0, 5)) + new string('☆', Math.Clamp(5 - rounded, 0, 5));
    }

    public static string AmendmentStatusLabel(AmendmentStatus status) => status switch
    {
        AmendmentStatus.Pending => "بانتظار الموافقة",
        AmendmentStatus.Approved => "تمت الموافقة",
        AmendmentStatus.Rejected => "مرفوض",
        _ => status.ToString()
    };

    public static Color AmendmentStatusColor(AmendmentStatus status) => status switch
    {
        AmendmentStatus.Pending => Color.Warning,
        AmendmentStatus.Approved => Color.Success,
        AmendmentStatus.Rejected => Color.Error,
        _ => Color.Default
    };

    public static string TimeAgo(DateTime utc)
    {
        var date = utc.Kind == DateTimeKind.Utc ? utc.ToLocalTime() : utc;
        var delta = DateTime.Now - date;

        if (delta.TotalMinutes < 1) return "الآن";
        if (delta.TotalMinutes < 60) return $"منذ {(int)delta.TotalMinutes} دقيقة";
        if (delta.TotalHours < 24) return $"منذ {(int)delta.TotalHours} ساعة";
        if (delta.TotalDays < 7) return $"منذ {(int)delta.TotalDays} يوم";
        return date.ToString("dd MMM yyyy");
    }

    public static string LocalDate(DateTime utc)
    {
        var date = utc.Kind == DateTimeKind.Utc ? utc.ToLocalTime() : utc;
        return date.ToString("dd MMM yyyy - HH:mm");
    }
}