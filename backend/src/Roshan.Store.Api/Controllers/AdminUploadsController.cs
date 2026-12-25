using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize(Policy = "AdminOnly"), Route("api/admin/uploads")]
public sealed class AdminUploadsController(IWebHostEnvironment environment, IConfiguration configuration) : ControllerBase
{
    private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };
    [HttpPost("product-image")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> ProductImage(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0 || file.Length > 5 * 1024 * 1024) return BadRequest(new { message = "تصویر باید حداکثر ۵ مگابایت باشد." });
        var extension = Path.GetExtension(file.FileName);
        if (!Allowed.Contains(extension) || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "فقط تصویر JPG، PNG یا WebP مجاز است." });
        await using (var probe = file.OpenReadStream())
        {
            var header = new byte[12];
            var read = await probe.ReadAsync(header, ct);
            var valid = extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
                ? read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF
                : extension.Equals(".png", StringComparison.OrdinalIgnoreCase)
                    ? read >= 8 && header.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
                    : read >= 12 && header.Take(4).SequenceEqual("RIFF"u8.ToArray()) && header.Skip(8).Take(4).SequenceEqual("WEBP"u8.ToArray());
            if (!valid) return BadRequest(new { message = "محتوای فایل با فرمت تصویر اعلام‌شده مطابقت ندارد." });
        }
        var root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var folder = Path.Combine(root, "uploads", "products"); Directory.CreateDirectory(folder);
        var name = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var path = Path.Combine(folder, name);
        await using (var stream = System.IO.File.Create(path)) await file.CopyToAsync(stream, ct);
        var baseUrl = configuration["App:PublicBaseUrl"]?.TrimEnd('/') ?? $"{Request.Scheme}://{Request.Host}";
        return Ok(new { url = $"{baseUrl}/uploads/products/{name}" });
    }
}
