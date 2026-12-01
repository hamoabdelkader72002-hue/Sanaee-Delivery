using MudBlazor;
using SanaeeAdmin.Models;

namespace SanaeeAdmin.Components.Shared;

/// <summary>تنسيقات مشتركة خاصة بصفحة التقييمات.</summary>
public static class ReviewFormat
{
    public static string DirectionLabel(string? direction) => direction switch
    {
        "CustomerToProvider" => "عميل ← مزوّد",
        "ProviderToCustomer" => "مزوّد ← عميل",
        _ => "غير محدد"
    };

    public static string DirectionLongLabel(string? direction) => direction switch
    {
        "CustomerToProvider" => "تقييم عميل لمزوّد",
        "ProviderToCustomer" => "تقييم مزوّد لعميل",
        _ => "اتجاه غير محدد"
    };

    public static Color DirectionColor(string? direction) => direction switch
    {
        "CustomerToProvider" => Color.Primary,
        "ProviderToCustomer" => Color.Info,
        _ => Color.Default
    };

    public static string DirectionIcon(string? direction) => direction switch
    {
        "CustomerToProvider" => Icons.Material.Filled.PersonPin,
        "ProviderToCustomer" => Icons.Material.Filled.Engineering,
        _ => Icons.Material.Filled.HelpOutline
    };

    public static string RatingStars(int rating)
    {
        var value = Math.Clamp(rating, 0, 5);
        return new string('★', value) + new string('☆', 5 - value);
    }

    public static Color RatingColor(int rating) => rating switch
    {
        >= 4 => Color.Success,
        3 => Color.Warning,
        _ => Color.Error
    };

    public static string RatingLabel(int rating) => $"{rating} من 5";

    public static string UserRoleLabel(UserType type) => type switch
    {
        UserType.Customer => "عميل",
        UserType.Provider => "مزوّد",
        UserType.Admin => "مدير",
        _ => "غير معروف"
    };

    public static Color UserRoleColor(UserType type) => type switch
    {
        UserType.Customer => Color.Info,
        UserType.Provider => Color.Primary,
        _ => Color.Default
    };

    public static string Initials(string? firstName, string? lastName)
    {
        var first = string.IsNullOrWhiteSpace(firstName) ? "" : firstName.Trim()[..1];
        var last = string.IsNullOrWhiteSpace(lastName) ? "" : lastName.Trim()[..1];
        return (first + last).ToUpperInvariant() is { Length: > 0 } initials ? initials : "?";
    }
}
