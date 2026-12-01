namespace SanaeeAdmin.Services;

/// <summary>
/// يحوّل قيمة «صورة المشكلة» القادمة من الـ API إلى مصدر قابل للعرض في المتصفح.
/// القيمة قد تكون رابطًا (http/https/../data) أو مسار ملف محلي على جهاز تشغيل الواجهة.
/// </summary>
public class PhotoResolver
{
    public PhotoItem Resolve(string raw)
    {
        var value = (raw ?? string.Empty).Trim();
        if (value.Length == 0)
            return new PhotoItem(value, null, PhotoKind.Missing);

        // رابط جاهز للاستخدام مباشرة في المتصفح
        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return new PhotoItem(value, value, PhotoKind.Url);
        }

        // مسار ملف محلي على نفس الجهاز: نقرأه من جهة الخادم ونحوّله إلى data URI
        try
        {
            if (File.Exists(value))
            {
                var bytes = File.ReadAllBytes(value);
                var mime = GetMimeType(value);
                var dataUri = $"data:{mime};base64,{Convert.ToBase64String(bytes)}";
                return new PhotoItem(value, dataUri, PhotoKind.LocalFile);
            }
        }
        catch
        {
            // يُتجاهل الخطأ ويُعرض كعنصر غير متاح
        }

        return new PhotoItem(value, null, PhotoKind.Unavailable);
    }

    private static string GetMimeType(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            ".webp" => "image/webp",
            ".svg" => "image/svg+xml",
            _ => "image/jpeg"
        };
    }
}

public enum PhotoKind
{
    Url,
    LocalFile,
    Missing,
    Unavailable
}

public record PhotoItem(string Raw, string? Source, PhotoKind Kind)
{
    public bool HasImage => Source is not null;
}
