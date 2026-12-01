using MudBlazor;
using SanaeeAdmin.Models;

namespace SanaeeAdmin.Components.Shared;

/// <summary>تسميات وألوان وأيقونات مشتركة لصفحة سجل التدقيق.</summary>
public static class AuditFormat
{
    // ---------- الكيان ----------

    public static string EntityLabel(string? entityName) => entityName switch
    {
        "User" => "مستخدم",
        "Wallet" => "محفظة",
        "Order" => "طلب",
        "Payment" => "دفعة",
        "OrderAmendment" => "تعديل اتفاق",
        "Category" => "??????",
        "ProviderDocument" => "????? ???????",
        "ProviderPenalty" => "????? ???????",
        "PaymentComplaint" => "شكوى دفع",
        _ => "كيان غير معروف"
    };

    public static string EntityIcon(string? entityName) => entityName switch
    {
        "User" => Icons.Material.Filled.Person,
        "Wallet" => Icons.Material.Filled.AccountBalanceWallet,
        "Order" => Icons.Material.Filled.ReceiptLong,
        "Payment" => Icons.Material.Filled.Payments,
        "OrderAmendment" => Icons.Material.Filled.EditNote,
        "Category" => Icons.Material.Filled.Category,
        "ProviderDocument" => Icons.Material.Filled.Description,
        "ProviderPenalty" => Icons.Material.Filled.Gavel,
        "PaymentComplaint" => Icons.Material.Filled.ReportProblem,
        _ => Icons.Material.Filled.Category
    };

    public static Color EntityColor(string? entityName) => entityName switch
    {
        "User" => Color.Info,
        "Wallet" => Color.Primary,
        "Order" => Color.Secondary,
        "Payment" => Color.Success,
        "OrderAmendment" => Color.Warning,
        "Category" => Color.Info,
        "ProviderDocument" => Color.Secondary,
        "ProviderPenalty" => Color.Error,
        "PaymentComplaint" => Color.Warning,
        _ => Color.Default
    };

    // ---------- الإجراء ----------

    public static string ActionLabel(string? action) => action switch
    {
        "DeActivate" => "إيقاف",
        "Activate" => "تفعيل",
        "Delete" => "حذف",
        "Restore" => "استعادة",
        "Canellation" => "إلغاء",
        "CashCollected" => "تحصيل نقدي",
        "DisputeResolved" => "حسم نزاع",
        "AmendmentApproved" => "اعتماد تعديل",
        "AmendmentRejected" => "رفض تعديل",
        "PaymentRefunded" => "استرداد دفعة",
        "PaymentCreated" => "إنشاء دفعة",
        "PaymentConfirmed" => "تأكيد دفعة",
        "PaymentFailed" => "فشل دفعة",
        "AdminWalletAdjustment" => "تعديل رصيد إداري",
        "ComplaintOpened" => "فتح شكوى",
        "ComplaintResolved" => "إغلاق شكوى","Update" => "تحديث","DocumentStatusChanged" => "تغيير حالة مستند","ProviderPenalized" => "غرامة مزوّد",
        _ => "إجراء"
    };

    public static string ActionIcon(string? action) => action switch
    {
        "DeActivate" => Icons.Material.Filled.PauseCircle,
        "Activate" => Icons.Material.Filled.PlayCircle,
        "Delete" => Icons.Material.Filled.Delete,
        "Restore" => Icons.Material.Filled.Restore,
        "Canellation" => Icons.Material.Filled.Cancel,
        "CashCollected" => Icons.Material.Filled.PriceCheck,
        "DisputeResolved" => Icons.Material.Filled.Gavel,
        "AmendmentApproved" => Icons.Material.Filled.CheckCircle,
        "AmendmentRejected" => Icons.Material.Filled.HighlightOff,
        "PaymentRefunded" => Icons.Material.Filled.Replay,
        "PaymentCreated" => Icons.Material.Filled.AddCard,
        "PaymentConfirmed" => Icons.Material.Filled.Verified,
        "PaymentFailed" => Icons.Material.Filled.MoneyOff,
        "AdminWalletAdjustment" => Icons.Material.Filled.AccountBalanceWallet,
        "ComplaintOpened" => Icons.Material.Filled.ReportProblem,
        "ComplaintResolved" => Icons.Material.Filled.TaskAlt,"Update" => Icons.Material.Filled.Edit,"DocumentStatusChanged" => Icons.Material.Filled.Description,"ProviderPenalized" => Icons.Material.Filled.Gavel,
        _ => Icons.Material.Filled.History
    };

    public static Color ActionColor(string? action) => action switch
    {
        "DeActivate" => Color.Warning,
        "Activate" => Color.Success,
        "Delete" => Color.Error,
        "Restore" => Color.Success,
        "Canellation" => Color.Error,
        "CashCollected" => Color.Success,
        "DisputeResolved" => Color.Info,
        "AmendmentApproved" => Color.Success,
        "AmendmentRejected" => Color.Error,
        "PaymentRefunded" => Color.Warning,
        "PaymentCreated" => Color.Info,
        "PaymentConfirmed" => Color.Success,
        "PaymentFailed" => Color.Error,
        "AdminWalletAdjustment" => Color.Primary,
        "ComplaintOpened" => Color.Warning,
        "ComplaintResolved" => Color.Success,"Update" => Color.Info,"DocumentStatusChanged" => Color.Info,"ProviderPenalized" => Color.Error,
        _ => Color.Default
    };

    // ---------- المنفّذ ----------

    public static string ActorTypeLabel(bool isSelfAction, UserType? role)
        => isSelfAction
            ? "إجراء ذاتي"
            : role == UserType.Admin ? "إجراء إداري" : "إجراء غير ذاتي";

    public static string ActorTypeShortLabel(bool isSelfAction, UserType? role)
        => isSelfAction
            ? "ذاتي"
            : role == UserType.Admin ? "إداري" : "غير ذاتي";

    public static Color ActorTypeColor(bool isSelfAction, UserType? role)
        => isSelfAction
            ? Color.Info
            : role == UserType.Admin ? Color.Secondary : Color.Warning;

    public static string ActorTypeIcon(bool isSelfAction, UserType? role)
        => isSelfAction
            ? Icons.Material.Filled.Person
            : role == UserType.Admin
                ? Icons.Material.Filled.AdminPanelSettings
                : Icons.Material.Filled.Person;

    public static string UserRoleLabel(UserType? type) => type switch
    {
        UserType.Admin => "مدير",
        UserType.Customer => "عميل",
        UserType.Provider => "مزوّد",
        _ => "غير معروف"
    };

    public static Color UserRoleColor(UserType? type) => type switch
    {
        UserType.Admin => Color.Secondary,
        UserType.Customer => Color.Info,
        UserType.Provider => Color.Primary,
        _ => Color.Default
    };

    public static string Initials(string? firstName, string? lastName, int fallbackId)
    {
        var first = string.IsNullOrWhiteSpace(firstName) ? "" : firstName.Trim()[..1];
        var last = string.IsNullOrWhiteSpace(lastName) ? "" : lastName.Trim()[..1];
        var initials = (first + last).ToUpperInvariant();
        return string.IsNullOrWhiteSpace(initials) ? fallbackId.ToString() : initials;
    }

    public static string Truncate(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return "—";
        var text = value.Trim();
        return text.Length <= max ? text : text[..max] + "…";
    }

    // ---------- عنوان IP ----------

    public static bool IsLoopbackIp(string? ip)
        => ip is "::1" or "127.0.0.1" or "::ffff:127.0.0.1" or "localhost";

    public static string IpAddressHint(string? ip)
        => IsLoopbackIp(ip)
            ? "عنوان اتصال محلي (localhost)، وليس عنوان الإنترنت العام للجهاز."
            : string.Empty;
}
