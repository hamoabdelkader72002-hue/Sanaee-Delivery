using SanaeeAdmin.Models;

namespace SanaeeAdmin.Services;

/// <summary>
/// يحوّل أيقونة الفئة (رابط ويب أو مسار ملف محلي على جهاز الخادم) إلى رابط قابل للعرض في المتصفح.
/// </summary>
public static class CategoryIconResolver
{
    /// <summary>امتدادات الصور المسموح بعرضها من ملفات الجهاز.</summary>
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".svg", ".ico" };

    /// <summary>هل القيمة رابط يمكن للمتصفح تحميله مباشرة (ويب أو data-uri)؟</summary>
    public static bool IsWebUrl(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
         value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
         value.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase));

    /// <summary>هل القيمة مسار ملف محلي مطلق (مثل E:\icons\cat.png)؟</summary>
    public static bool IsLocalPath(string? value) =>
        !string.IsNullOrWhiteSpace(value) && Path.IsPathRooted(value);

    /// <summary>يتحقق من وجود الملف المحلي وأن امتداده صورة مدعومة.</summary>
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

    /// <summary>
    /// رابط الصورة الذي يعرضه المتصفح، أو null إذا لم تكن الأيقونة متاحة (فيعرض الواجهة الحرف الأول).
    /// </summary>
    public static string? Resolve(CategoryDto? category)
    {
        var icon = category?.IconUrl?.Trim();
        if (string.IsNullOrWhiteSpace(icon)) return null;

        if (IsWebUrl(icon)) return icon;

        // مسار داخل موقع الويب (مثل /images/plumbing.png)
        if (icon.StartsWith('/')) return icon;

        // ملف على قرص الخادم: نخدمه عبر نقطة نهاية مخصّصة
        if (IsLocalPath(icon) && LocalFileIsUsable(icon))
            return $"/category-icon/{category!.CategoryId}";

        return null;
    }

    /// <summary>نوع المحتوى المناسب لامتداد الصورة، أو null إذا كان الامتداد غير مدعوم.</summary>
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
