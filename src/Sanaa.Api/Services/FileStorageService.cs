namespace Sanaa.Api.Services;

public class FileStorageService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxBytes = 5 * 1024 * 1024; // 5MB
    private readonly IWebHostEnvironment _env;
    public FileStorageService(IWebHostEnvironment env) => _env = env;

    public async Task<string> SaveImageAsync(IFormFile file, string folder)
    {
        if (file.Length == 0) throw new InvalidOperationException("الملف فارغ");
        if (file.Length > MaxBytes) throw new InvalidOperationException("حجم الصورة يتجاوز 5 ميجابايت");
        var ext = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(ext)) throw new InvalidOperationException("صيغة الصورة غير مدعومة (المسموح: jpg, png, webp)");

        // Verify image signature (magic bytes) - block executables / renamed files
        using var head = file.OpenReadStream();
        var sig = new byte[12];
        var read = await head.ReadAsync(sig, 0, 12);
        if (!IsImageSignature(sig, read)) throw new InvalidOperationException("محتوى الملف ليس صورة صالحة");

        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var dir = Path.Combine(webRoot, "uploads", folder);
        Directory.CreateDirectory(dir);
        var name = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var path = Path.Combine(dir, name);
        await using (var fs = new FileStream(path, FileMode.Create))
        {
            head.Position = 0;
            await head.CopyToAsync(fs);
        }
        return $"/uploads/{folder}/{name}";
    }

    // Private storage (outside web root) for booking attachments; served only via an authorized endpoint
    public async Task<string> SavePrivateImageAsync(IFormFile file)
    {
        if (file.Length == 0) throw new InvalidOperationException("الملف فارغ");
        if (file.Length > MaxBytes) throw new InvalidOperationException("حجم الصورة يتجاوز 5 ميجابايت");
        var ext = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(ext)) throw new InvalidOperationException("صيغة الصورة غير مدعومة (المسموح: jpg, png, webp)");
        using var head = file.OpenReadStream();
        var sig = new byte[12];
        var read = await head.ReadAsync(sig, 0, 12);
        if (!IsImageSignature(sig, read)) throw new InvalidOperationException("محتوى الملف ليس صورة صالحة");
        var dir = Path.Combine(_env.ContentRootPath, "App_Data", "booking-attachments");
        Directory.CreateDirectory(dir);
        var name = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        await using (var fs = new FileStream(Path.Combine(dir, name), FileMode.Create))
        {
            head.Position = 0;
            await head.CopyToAsync(fs);
        }
        return name;
    }

    public string? GetPrivateAttachmentPath(string name)
    {
        // only a plain generated file name is accepted; no path traversal
        if (string.IsNullOrWhiteSpace(name) || name != Path.GetFileName(name)) return null;
        if (!AllowedExtensions.Contains(Path.GetExtension(name))) return null;
        var path = Path.Combine(_env.ContentRootPath, "App_Data", "booking-attachments", name);
        return File.Exists(path) ? path : null;
    }

    public void Delete(string? publicUrl)
    {
        if (string.IsNullOrEmpty(publicUrl) || !publicUrl.StartsWith("/uploads/")) return;
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var path = Path.Combine(webRoot, publicUrl.TrimStart('/'));
        if (File.Exists(path)) File.Delete(path);
    }

    private static bool IsImageSignature(byte[] b, int len)
    {
        if (len >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return true; // JPEG
        if (len >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return true; // PNG
        if (len >= 12 && b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46 && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50) return true; // WEBP
        return false;
    }
}
