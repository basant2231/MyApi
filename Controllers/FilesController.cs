using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;

namespace MyApi.Controllers;

/// <summary>
/// Validated multipart file uploads persisted locally under `App_Data/uploads/` (swap storage backend
/// to S3 / Azure Blob for multi-instance production). Enforces allowlisted extensions, magic bytes,
/// randomized filenames, and NRP 5 MB size cap.
/// </summary>
[ApiController]
[Route("api/files")]
[Produces("application/json")]
public class FilesController : ControllerBase
{
    private const long MaxUploadBytes = 5 * 1024 * 1024; // 5 MB per NRP spec
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "cover", "avatar", "pdf", "complaint_attachment", "submission_cover",
        "submission_copyright", "verification_doc", "message_attachment", "achievement_icon", "other"
    };
    private static readonly HashSet<string> PrivateTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "complaint_attachment", "verification_doc", "message_attachment"
    };

    private readonly AppDbContext _db;
    private readonly string _uploadRoot;

    public FilesController(AppDbContext db, IHostEnvironment env)
    {
        _db = db;
        _uploadRoot = Path.GetFullPath(Path.Combine(env.ContentRootPath, "App_Data", "uploads"));
        Directory.CreateDirectory(_uploadRoot);
    }

    [Authorize]
    [HttpPost("upload")]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    public async Task<IActionResult> Upload(
        IFormFile file,
        [FromForm] string type = "other",
        [FromForm] string? altText = null)
    {
        if (file is null || file.Length == 0)
            return BadRequest(ApiResponse.Fail("A non-empty file is required."));
        if (file.Length > MaxUploadBytes)
            return BadRequest(ApiResponse.Fail("File exceeds the 5 MB limit."));

        var normalizedType = type.Trim().ToLowerInvariant();
        if (!AllowedTypes.Contains(normalizedType))
            return BadRequest(ApiResponse.Fail("Invalid asset type."));

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp" or ".pdf"))
            return BadRequest(ApiResponse.Fail("Only JPG, PNG, WEBP, and PDF files are allowed."));

        byte[] header = new byte[12];
        await using (var peek = file.OpenReadStream())
        {
            var read = await peek.ReadAsync(header.AsMemory(0, header.Length));
            var detectedMime = DetectMimeFromMagicBytes(ext, header.AsSpan(0, read));
            if (detectedMime is null)
                return BadRequest(ApiResponse.Fail("File contents do not match an allowed image or PDF format."));

            var storedName = $"{Guid.NewGuid():N}{ext}";
            var destPath = Path.GetFullPath(Path.Combine(_uploadRoot, storedName));
            if (!destPath.StartsWith(_uploadRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                return BadRequest(ApiResponse.Fail("Invalid destination path."));

            await using (var fs = System.IO.File.Create(destPath))
            {
                await file.CopyToAsync(fs);
            }

            var asset = new Asset
            {
                Url = $"/api/files/{storedName}",
                Type = normalizedType,
                AltText = altText?.Trim(),
                MimeType = detectedMime,
                FileSizeBytes = file.Length,
                CreatedAt = DateTime.UtcNow
            };
            _db.Assets.Add(asset);
            await _db.SaveChangesAsync();

            // Canonical download route references database Asset ID
            asset.Url = $"/api/files/{asset.Id}/content?ref={storedName}";
            await _db.SaveChangesAsync();

            return StatusCode(201, ApiResponse<Asset>.Created(asset, "File uploaded successfully."));
        }
    }

    [HttpGet("{id:long}/content")]
    public async Task<IActionResult> Download(long id)
    {
        var asset = await _db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        if (asset is null)
            return NotFound(ApiResponse.Fail("File not found.", 404));

        if (PrivateTypes.Contains(asset.Type) && User.Identity?.IsAuthenticated != true)
            return Unauthorized(ApiResponse.Fail("Authentication required to view this file.", 401));

        var fileName = ExtractStoredFileName(asset.Url);
        if (fileName is null)
            return NotFound(ApiResponse.Fail("File is not hosted locally.", 404));

        var fullPath = Path.GetFullPath(Path.Combine(_uploadRoot, fileName));
        if (!fullPath.StartsWith(_uploadRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || !System.IO.File.Exists(fullPath))
            return NotFound(ApiResponse.Fail("File content not found.", 404));

        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(fullPath, asset.MimeType ?? "application/octet-stream");
    }

    public static string? DetectMimeFromMagicBytes(string extension, ReadOnlySpan<byte> header)
    {
        if (extension is ".jpg" or ".jpeg")
            return header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF
                ? "image/jpeg" : null;

        if (extension == ".png")
            return header.Length >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A
                ? "image/png" : null;

        if (extension == ".webp")
            return header.Length >= 12 && header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F'
                && header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P'
                ? "image/webp" : null;

        if (extension == ".pdf")
            return header.Length >= 5 && header[0] == (byte)'%' && header[1] == (byte)'P' && header[2] == (byte)'D' && header[3] == (byte)'F' && header[4] == (byte)'-'
                ? "application/pdf" : null;

        return null;
    }

    private static string? ExtractStoredFileName(string url)
    {
        var marker = "?ref=";
        var idx = url.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return null;
        var candidate = url[(idx + marker.Length)..];
        return Path.GetFileName(candidate) == candidate && !candidate.Contains("..") ? candidate : null;
    }
}
