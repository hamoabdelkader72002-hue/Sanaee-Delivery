using MudBlazor;
using SanaeeAdmin.Models;

namespace SanaeeAdmin.Components.Shared;

/// <summary>تنسيق العرض المشترك للأصناف (ألوان/أيقونات/تسميات عربية).</summary>
public static class StatusFormat
{
    // ---------- الطلبات ----------
    public static string OrderLabel(OrderStatus s) => s switch
    {
        OrderStatus.Pending => "بانتظار العروض",
        OrderStatus.OfferAccepted => "تم قبول عرض",
        OrderStatus.InProgress => "قيد التنفيذ",
        OrderStatus.Completed => "مكتمل",
        OrderStatus.Cancelled => "ملغي",
        _ => s.ToString()
    };

    public static Color OrderColor(OrderStatus s) => s switch
    {
        OrderStatus.Pending => Color.Warning,
        OrderStatus.OfferAccepted => Color.Info,
        OrderStatus.InProgress => Color.Primary,
        OrderStatus.Completed => Color.Success,
        OrderStatus.Cancelled => Color.Error,
        _ => Color.Default
    };

    public static string OrderIcon(OrderStatus s) => s switch
    {
        OrderStatus.Pending => Icons.Material.Filled.HourglassEmpty,
        OrderStatus.OfferAccepted => Icons.Material.Filled.ThumbUp,
        OrderStatus.InProgress => Icons.Material.Filled.Build,
        OrderStatus.Completed => Icons.Material.Filled.CheckCircle,
        OrderStatus.Cancelled => Icons.Material.Filled.Cancel,
        _ => Icons.Material.Filled.Circle
    };

    // ---------- العروض ----------
    public static string OfferLabel(OfferStatus s) => s switch
    {
        OfferStatus.Pending => "بانتظار قرار العميل",
        OfferStatus.Accepted => "مقبول",
        OfferStatus.Rejected => "مرفوض",
        OfferStatus.Expired => "منتهي الصلاحية",
        OfferStatus.Cancelled => "مسحوب",
        _ => s.ToString()
    };

    public static Color OfferColor(OfferStatus s) => s switch
    {
        OfferStatus.Pending => Color.Warning,
        OfferStatus.Accepted => Color.Success,
        OfferStatus.Rejected => Color.Error,
        OfferStatus.Expired => Color.Default,
        OfferStatus.Cancelled => Color.Default,
        _ => Color.Default
    };

    // ---------- المدفوعات ----------
    public static string PaymentLabel(PaymentStatus s) => s switch
    {
        PaymentStatus.Pending => "معلّق",
        PaymentStatus.Success => "ناجح",
        PaymentStatus.Failed => "فشل",
        PaymentStatus.Refunded => "مُسترد",
        PaymentStatus.Disputed => "نزاع",
        _ => s.ToString()
    };

    public static Color PaymentColor(PaymentStatus s) => s switch
    {
        PaymentStatus.Pending => Color.Warning,
        PaymentStatus.Success => Color.Success,
        PaymentStatus.Failed => Color.Error,
        PaymentStatus.Refunded => Color.Info,
        PaymentStatus.Disputed => Color.Error,
        _ => Color.Default
    };

    public static string MethodLabel(PaymentMethod m) => m switch
    {
        PaymentMethod.Cash => "نقدًا",
        PaymentMethod.CreditCard => "بطاقة بنكية",
        PaymentMethod.Wallet => "المحفظة",
        PaymentMethod.Fawry => "فوري",
        PaymentMethod.VodafoneCash => "فودافون كاش",
        _ => m.ToString()
    };

    public static string PaymentTypeLabel(PaymentType t) => t switch
    {
        PaymentType.OrderPayment => "دفع طلب",
        PaymentType.WalletTopUp => "شحن محفظة",
        PaymentType.SubscriptionFee => "رسوم اشتراك",
        _ => t.ToString()
    };

    public static string MethodIcon(PaymentMethod m) => m switch
    {
        PaymentMethod.Cash => Icons.Material.Filled.Payments,
        PaymentMethod.CreditCard => Icons.Material.Filled.CreditCard,
        PaymentMethod.Wallet => Icons.Material.Filled.AccountBalanceWallet,
        PaymentMethod.Fawry => Icons.Material.Filled.Storefront,
        PaymentMethod.VodafoneCash => Icons.Material.Filled.PhoneAndroid,
        _ => Icons.Material.Filled.Paid
    };

    public static string PaymentStatusIcon(PaymentStatus s) => s switch
    {
        PaymentStatus.Pending => Icons.Material.Filled.HourglassEmpty,
        PaymentStatus.Success => Icons.Material.Filled.CheckCircle,
        PaymentStatus.Failed => Icons.Material.Filled.Cancel,
        PaymentStatus.Refunded => Icons.Material.Filled.Undo,
        PaymentStatus.Disputed => Icons.Material.Filled.Gavel,
        _ => Icons.Material.Filled.HelpOutline
    };

    // ---------- تعديلات الاتفاق ----------
    public static string AmendmentStatusLabel(AmendmentStatus s) => s switch
    {
        AmendmentStatus.Pending => "بانتظار الموافقة",
        AmendmentStatus.Approved => "معتمد",
        AmendmentStatus.Rejected => "مرفوض",
        _ => s.ToString()
    };

    public static Color AmendmentStatusColor(AmendmentStatus s) => s switch
    {
        AmendmentStatus.Pending => Color.Warning,
        AmendmentStatus.Approved => Color.Success,
        AmendmentStatus.Rejected => Color.Error,
        _ => Color.Default
    };

    public static string AmendmentRequesterLabel(AmendmentRequesterRole r) => r switch
    {
        AmendmentRequesterRole.Customer => "العميل",
        AmendmentRequesterRole.Provider => "المزوّد",
        AmendmentRequesterRole.Admin => "الإدارة",
        _ => r.ToString()
    };

    // ---------- المستخدمون ----------
    public static string UserTypeLabel(UserType t) => t switch
    {
        UserType.Admin => "مدير",
        UserType.Customer => "عميل",
        UserType.Provider => "مزوّد خدمة",
        _ => t.ToString()
    };

    // ---------- أسباب الإلغاء ----------
    public static string CancelReasonAudienceLabel(UserType t) => t switch
    {
        UserType.Customer => "العملاء",
        UserType.Provider => "المزوّدون",
        UserType.Admin => "الإدارة",
        _ => t.ToString()
    };

    public static Color CancelReasonAudienceColor(UserType t) => t switch
    {
        UserType.Customer => Color.Info,
        UserType.Provider => Color.Primary,
        UserType.Admin => Color.Secondary,
        _ => Color.Default
    };

    public static string CancelReasonAudienceIcon(UserType t) => t switch
    {
        UserType.Customer => Icons.Material.Filled.People,
        UserType.Provider => Icons.Material.Filled.Engineering,
        UserType.Admin => Icons.Material.Filled.AdminPanelSettings,
        _ => Icons.Material.Filled.HelpOutline
    };

    // ---------- المزوّدون ----------
    public static string AvailabilityLabel(bool available) => available ? "متاح" : "غير متاح";

    public static Color AvailabilityColor(bool available) => available ? Color.Success : Color.Default;

    public static string AvailabilityIcon(bool available) => available
        ? Icons.Material.Filled.OnlinePrediction
        : Icons.Material.Filled.DoNotDisturb;

    public static string ProviderStatusLabel(ProviderStatus s) => s switch
    {
        ProviderStatus.Active => "نشط",
        ProviderStatus.Suspended => "موقوف",
        ProviderStatus.Inactive => "غير نشط",
        _ => s.ToString()
    };

    public static Color ProviderStatusColor(ProviderStatus s) => s switch
    {
        ProviderStatus.Active => Color.Success,
        ProviderStatus.Suspended => Color.Warning,
        ProviderStatus.Inactive => Color.Default,
        _ => Color.Default
    };

    public static string ApplicationLabel(ApplicationStatus s) => s switch
    {
        ApplicationStatus.Pending => "قيد المراجعة",
        ApplicationStatus.Approved => "مقبول",
        ApplicationStatus.Rejected => "مرفوض",
        ApplicationStatus.ActionRequired => "مطلوب إجراء",
        _ => s.ToString()
    };

    public static Color ApplicationColor(ApplicationStatus s) => s switch
    {
        ApplicationStatus.Pending => Color.Warning,
        ApplicationStatus.Approved => Color.Success,
        ApplicationStatus.Rejected => Color.Error,
        ApplicationStatus.ActionRequired => Color.Info,
        _ => Color.Default
    };

    // ---------- المستندات ----------
    public static string DocumentTypeLabel(DocumentType t) => t switch
    {
        DocumentType.NationalId => "بطاقة الرقم القومي",
        DocumentType.CriminalRecord => "الفيش والتشبيه",
        DocumentType.WorkPermit => "تصريح العمل",
        DocumentType.PersonalPhoto => "صورة شخصية",
        _ => t.ToString()
    };

    public static string DocumentStatusLabel(DocumentStatus s) => s switch
    {
        DocumentStatus.Pending => "قيد المراجعة",
        DocumentStatus.Approved => "مقبول",
        DocumentStatus.Rejected => "مرفوض",
        DocumentStatus.Expired => "منتهي",
        DocumentStatus.ReUploadRequired => "يجب رفعه مجددًا",
        _ => s.ToString()
    };

    public static Color DocumentStatusColor(DocumentStatus s) => s switch
    {
        DocumentStatus.Pending => Color.Warning,
        DocumentStatus.Approved => Color.Success,
        DocumentStatus.Rejected => Color.Error,
        DocumentStatus.Expired => Color.Default,
        DocumentStatus.ReUploadRequired => Color.Info,
        _ => Color.Default
    };

    // ---------- المحافظ ----------
    public static string TransactionTypeLabel(TransactionType t) => t switch
    {
        TransactionType.Deposit => "إيداع",
        TransactionType.Withdrawal => "سحب",
        TransactionType.OrderPayment => "دفع طلب",
        TransactionType.OrderEarning => "أرباح طلب",
        TransactionType.PlatformCommission => "عمولة المنصة",
        TransactionType.Refund => "استرداد",
        TransactionType.AdminAdjustment => "تعديل إداري",
        TransactionType.ProviderPenalty => "غرامة مزوّد",
        TransactionType.OrderEarningReversal => "عكس أرباح الطلب",
        TransactionType.PlatformCommissionReversal => "عكس عمولة المنصة",
        TransactionType.TopUpReversal => "عكس تعبئة المحفظة",
        TransactionType.CashCollectedByProvider => "عهدة نقدية للفني",
        _ => t.ToString()
    };

    public static Color TransactionTypeColor(TransactionType t) => t switch
    {
        TransactionType.Deposit => Color.Success,
        TransactionType.Withdrawal => Color.Error,
        TransactionType.OrderPayment => Color.Warning,
        TransactionType.OrderEarning => Color.Success,
        TransactionType.PlatformCommission => Color.Info,
        TransactionType.Refund => Color.Info,
        TransactionType.AdminAdjustment => Color.Primary,
        TransactionType.ProviderPenalty => Color.Error,
        TransactionType.OrderEarningReversal => Color.Warning,
        TransactionType.PlatformCommissionReversal => Color.Info,
        TransactionType.TopUpReversal => Color.Error,
        TransactionType.CashCollectedByProvider => Color.Warning,
        _ => Color.Default
    };

    public static bool IsCredit(TransactionType t) => t is TransactionType.Deposit
        or TransactionType.OrderEarning
        or TransactionType.Refund
        or TransactionType.PlatformCommissionReversal;

    public static bool IsDebit(TransactionType t) => t is TransactionType.Withdrawal
        or TransactionType.OrderPayment
        or TransactionType.PlatformCommission
        or TransactionType.ProviderPenalty
        or TransactionType.OrderEarningReversal
        or TransactionType.TopUpReversal
        or TransactionType.CashCollectedByProvider;

    public static string Money(decimal value) => $"{value:N0} ج.م";

    /// <summary>مبلغ بالفلس (مناسق للحركات والأرصدة الدقيقة).</summary>
    public static string MoneyExact(decimal value) => $"{value:N2} ج.م";
}
