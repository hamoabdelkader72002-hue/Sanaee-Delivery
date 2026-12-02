using MudBlazor;
using SanaeeProvider.Models;

namespace SanaeeProvider.Components.Shared;

public static class ProviderFormat
{
    public static string OrderStatusLabel(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "بانتظار العروض",
        OrderStatus.OfferAccepted => "تم قبول عرضك",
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
        OfferStatus.Pending => "بانتظار قرار العميل",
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

    // ---------- مستندات التوثيق ----------
    public static string DocumentTypeLabel(DocumentType type) => type switch
    {
        DocumentType.NationalId => "بطاقة الرقم القومي",
        DocumentType.CriminalRecord => "الفيش والتشبيه",
        DocumentType.WorkPermit => "تصريح العمل",
        _ => type.ToString()
    };

    public static string DocumentStatusLabel(DocumentStatus status) => status switch
    {
        DocumentStatus.Pending => "قيد المراجعة",
        DocumentStatus.Approved => "مقبول",
        DocumentStatus.Rejected => "مرفوض",
        DocumentStatus.Expired => "منتهي",
        DocumentStatus.ReUploadRequired => "يجب رفعه مجددًا",
        _ => status.ToString()
    };

    public static Color DocumentStatusColor(DocumentStatus status) => status switch
    {
        DocumentStatus.Pending => Color.Warning,
        DocumentStatus.Approved => Color.Success,
        DocumentStatus.Rejected => Color.Error,
        DocumentStatus.Expired => Color.Default,
        DocumentStatus.ReUploadRequired => Color.Info,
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

    public static string Stars(double rating)
    {
        var rounded = (int)Math.Round(rating);
        return new string('★', Math.Clamp(rounded, 0, 5)) + new string('☆', Math.Clamp(5 - rounded, 0, 5));
    }
}