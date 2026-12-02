using Microsoft.AspNetCore.Components.Forms;

namespace SanaeeCustomer.Services;

/// <summary>
/// حفظ ملفات المحادثة (صور/فيديو/صوت) على الخادم وإتاحتها عبر /uploads.
/// </summary>
public class MediaStorage
{
    private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp",
        ".mp4", ".webm", ".mov", ".m4v", ".ogg",
        ".mp3", ".wav", ".m4a", ".aac",
        ".pdf", ".doc", ".docx"
    };

    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;

    public MediaStorage(IWebHostEnvironment env, IConfiguration config)
    {
        _env = env;
        _config = config;
    }

    public long MaxBytes => 30L * 1024 * 1024;

    public string UploadsFolder
    {
        get
        {
            var folder = Path.Combine(_env.ContentRootPath, "wwwroot", "uploads");
            Directory.CreateDirectory(folder);
            return folder;
        }
    }

    public async Task<string?> SaveAsync(byte[] bytes, string fileName)
    {
        if (bytes.Length == 0 || bytes.Length > MaxBytes) return null;

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (!Allowed.Contains(ext)) return null;

        var name = $"{Guid.NewGuid():N}{ext}";
        var path = Path.Combine(UploadsFolder, name);
        await File.WriteAllBytesAsync(path, bytes);

        var baseUrl = (_config["PublicBaseUrl"] ?? "http://localhost:5136/").TrimEnd('/');
        return $"{baseUrl}/uploads/{name}";
    }

    public static string? ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".bmp" => "image/bmp",
        ".mp4" => "video/mp4",
        ".webm" => "video/webm",
        ".mov" => "video/quicktime",
        ".m4v" => "video/x-m4v",
        ".mp3" => "audio/mpeg",
        ".wav" => "audio/wav",
        ".ogg" => "audio/ogg",
        ".m4a" => "audio/mp4",
        ".aac" => "audio/aac",
        ".pdf" => "application/pdf",
        ".doc" => "application/msword",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        _ => null
    };
}