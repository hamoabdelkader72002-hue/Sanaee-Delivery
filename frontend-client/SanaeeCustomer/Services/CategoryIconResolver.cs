using SanaeeCustomer.Models;

namespace SanaeeCustomer.Services;

/// <summary>
/// يحوّل أيقونة التصنيف إلى رابط قابل للعرض في المتصفح.
/// يدعم روابط الويب، المسارات النسبية، والملفات المحلية عبر /category-icon/{id}.
/// </summary>
public static class CategoryIconResolver
{
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".svg", ".ico" };

    public static bool IsWebUrl(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
         value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
         value.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase));

    public static bool IsLocalPath(string? value) =>
        !string.IsNullOrWhiteSpace(value) && Path.IsPathRooted(value);

    public static bool LocalFileIsUsable(string path)
    {
        try
        {
            return File.Exists(path) && AllowedExtensions.Contains(Path.GetExtension(path));
        }
        catch
        {
            return false;
        }
    }

    public static string? Resolve(CategoryItem? category)
    {
        var icon = category?.IconUrl?.Trim();
        if (string.IsNullOrWhiteSpace(icon)) return null;

        if (IsWebUrl(icon)) return icon;
        if (icon.StartsWith('/')) return icon;
        if (IsLocalPath(icon) && LocalFileIsUsable(icon)) return $"/category-icon/{category!.CategoryId}";

        return null;
    }

    /// <summary>نفس المنطق لكن بمعرّف التصنيف ورابط الأيقونة مباشرة (لأنواع غير CategoryItem).</summary>
    public static string? Resolve(int categoryId, string? iconUrl)
    {
        var icon = iconUrl?.Trim();
        if (string.IsNullOrWhiteSpace(icon)) return null;

        if (IsWebUrl(icon)) return icon;
        if (icon.StartsWith('/')) return icon;
        if (IsLocalPath(icon) && LocalFileIsUsable(icon)) return $"/category-icon/{categoryId}";

        return null;
    }

    public static string? GetContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".bmp" => "image/bmp",
        ".svg" => "image/svg+xml",
        ".ico" => "image/x-icon",
        _ => null
    };
}