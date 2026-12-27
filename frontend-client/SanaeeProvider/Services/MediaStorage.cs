using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Components.Forms;

namespace SanaeeProvider.Services;

/// <summary>
/// حفظ ملفات المحادثة/المستندات خارج wwwroot، وإتاحتها فقط عبر روابط موقّعة (HMAC)
/// على /uploads/{fileName}?token=... مع فحص توقيع المحتوى (magic bytes) وليس الامتداد فقط.
/// </summary>
public class MediaStorage
{
    private const string DevelopmentSigningKey = "dev-only-upload-signing-key-change-me-32chars";

    private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp",
        ".mp4", ".webm", ".mov", ".m4v", ".ogg",
        ".mp3", ".wav", ".m4a", ".aac",
        ".pdf", ".doc", ".docx"
    };

    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;
    private readonly string _signingKey;

    public MediaStorage(IWebHostEnvironment env, IConfiguration config)
    {
        _env = env;
        _config = config;

        var configuredKey = _config["MediaStorage:SigningKey"];
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            if (!_env.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "MediaStorage:SigningKey is required outside Development to sign upload URLs.");
            }

            configuredKey = DevelopmentSigningKey;
        }
        else if (configuredKey.Length < 32)
        {
            throw new InvalidOperationException("MediaStorage:SigningKey must be at least 32 characters.");
        }

        _signingKey = configuredKey;
    }

    public long MaxBytes => 30L * 1024 * 1024;

    /// <summary>مجلد التخزين خارج wwwroot (غير مخدوم مباشرة كملفات ثابتة).</summary>
    public string UploadsFolder
    {
        get
        {
            var configuredPath = _config["MediaStorage:StoragePath"];
            var folder = string.IsNullOrWhiteSpace(configuredPath)
                ? Path.Combine(_env.ContentRootPath, "App_Data", "uploads")
                : configuredPath;

            Directory.CreateDirectory(folder);
            return folder;
        }
    }

    public async Task<string?> SaveAsync(byte[] bytes, string fileName)
    {
        if (bytes.Length == 0 || bytes.Length > MaxBytes) return null;

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (!Allowed.Contains(ext)) return null;
        if (!IsAllowedContent(bytes, ext)) return null;

        var name = $"{Guid.NewGuid():N}{ext}";
        var path = Path.Combine(UploadsFolder, name);
        await File.WriteAllBytesAsync(path, bytes);

        var baseUrl = (_config["PublicBaseUrl"] ?? "http://localhost:5137/").TrimEnd('/');
        var token = ComputeToken(name);
        return $"{baseUrl}/uploads/{name}?token={Uri.EscapeDataString(token)}";
    }

    /// <summary>يتحقق من أن التوكن HMAC-SHA256 صادر عن هذا الخادم لنفس اسم الملف.</summary>
    public bool ValidateToken(string fileName, string? token)
    {
        if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(token))
            return false;

        var expected = ComputeToken(fileName);
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var actualBytes = Encoding.UTF8.GetBytes(token);

        return expectedBytes.Length == actualBytes.Length &&
               CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }

    /// <summary>يُعيد المسار الكامل داخل مجلد التخزين فقط (يمنع Path Traversal).</summary>
    public string? GetFilePath(string fileName)
    {
        var safe = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safe) || !string.Equals(safe, fileName, StringComparison.Ordinal))
            return null;

        var root = Path.GetFullPath(UploadsFolder);
        var candidate = Path.GetFullPath(Path.Combine(root, safe));

        var rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar)
            ? root
            : root + Path.DirectorySeparatorChar;

        return candidate.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase)
            ? candidate
            : null;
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

    private string ComputeToken(string fileName)
    {
        var mac = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(_signingKey),
            Encoding.UTF8.GetBytes($"uploads:{fileName}"));

        return Convert.ToBase64String(mac)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    /// <summary>فحص التوقيع الثنائي للملف (magic bytes) حسب الامتداد المسموح.</summary>
    private static bool IsAllowedContent(byte[] bytes, string ext) => ext switch
    {
        ".png" => StartsWith(bytes, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A),
        ".jpg" or ".jpeg" => StartsWith(bytes, 0xFF, 0xD8, 0xFF),
        ".gif" => StartsWith(bytes, "GIF87a") || StartsWith(bytes, "GIF89a"),
        ".webp" => StartsWith(bytes, "RIFF") && BytesAt(bytes, 8, "WEBP"),
        ".bmp" => bytes.Length >= 14 && StartsWith(bytes, 0x42, 0x4D),
        ".mp4" or ".m4v" or ".mov" => BytesAt(bytes, 4, "ftyp") || BytesAt(bytes, 4, "moov") ||
                                     BytesAt(bytes, 4, "mdat") || BytesAt(bytes, 4, "wide"),
        ".webm" => StartsWith(bytes, 0x1A, 0x45, 0xDF, 0xA3),
        ".ogg" => StartsWith(bytes, "OggS"),
        ".mp3" => StartsWith(bytes, "ID3") ||
                  (bytes.Length >= 2 && bytes[0] == 0xFF && (bytes[1] & 0xE0) == 0xE0),
        ".wav" => StartsWith(bytes, "RIFF") && BytesAt(bytes, 8, "WAVE"),
        ".m4a" => BytesAt(bytes, 4, "ftyp"),
        ".aac" => StartsWith(bytes, "ID3") ||
                  (bytes.Length >= 2 && bytes[0] == 0xFF && (bytes[1] & 0xF6) == 0xF0),
        ".pdf" => StartsWith(bytes, "%PDF-"),
        ".doc" => StartsWith(bytes, 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1),
        ".docx" => StartsWith(bytes, 0x50, 0x4B, 0x03, 0x04),
        _ => false
    };

    private static bool StartsWith(byte[] bytes, params byte[] signature)
    {
        if (bytes.Length < signature.Length) return false;

        for (var i = 0; i < signature.Length; i++)
        {
            if (bytes[i] != signature[i]) return false;
        }

        return true;
    }

    private static bool StartsWith(byte[] bytes, string signature)
        => BytesAt(bytes, 0, signature);

    private static bool BytesAt(byte[] bytes, int offset, string ascii)
    {
        if (offset < 0 || bytes.Length < offset + ascii.Length) return false;

        for (var i = 0; i < ascii.Length; i++)
        {
            if (bytes[offset + i] != (byte)ascii[i]) return false;
        }

        return true;
    }
}
