using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Services;

namespace MyApi.Controllers;

/// <summary>
/// Validated multipart file uploads persisted through <see cref="IFileStorageService"/>
/// (default local `App_Data/uploads/`; swap DI registration to S3 / Azure Blob for multi-instance hosting).
/// Enforces allowlisted extensions, magic bytes, randomized filenames, and NRP 5 MB size cap.
/// </summary>
[ApiController]
[Route("api/files")]
[Tags("Files")]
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
    private readonly IFileStorageService _storage;

    public FilesController(AppDbContext db, IFileStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    [Authorize]
    [HttpPost("upload")]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    [ProducesResponseType(typeof(ApiResponse<Asset>), StatusCodes.Status201Created)]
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
            await using (var uploadStream = file.OpenReadStream())
            {
                storedName = await _storage.SaveAsync(storedName, uploadStream, HttpContext.RequestAborted);
            }

            var asset = new Asset
            {
                Url = $"/api/files/{storedName}",
                Type = normalizedType,
                AltText = altText?.Trim(),
                MimeType = detectedMime,
                FileSizeBytes = file.Length,
                OwnerUserId = GetUserId(),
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
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> Download(long id)
    {
        var asset = await _db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        if (asset is null)
            return NotFound(ApiResponse.Fail("File not found.", 404));

        if (PrivateTypes.Contains(asset.Type))
        {
            var callerId = GetUserId();
            if (callerId is null)
                return Unauthorized(ApiResponse.Fail("Authentication required to view this file.", 401));

            var isOwner = asset.OwnerUserId.HasValue && asset.OwnerUserId.Value == callerId.Value;
            if (!isOwner && !IsStaff())
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("You do not have permission to access this file.", 403));
        }

        var fileName = ExtractStoredFileName(asset.Url);
        if (fileName is null)
            return NotFound(ApiResponse.Fail("File is not hosted locally.", 404));

        var stream = await _storage.OpenReadAsync(fileName, HttpContext.RequestAborted);
        if (stream is null)
            return NotFound(ApiResponse.Fail("File content not found.", 404));

        Response.Headers.XContentTypeOptions = "nosniff";
        return File(stream, asset.MimeType ?? "application/octet-stream", enableRangeProcessing: true);
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }

    private bool IsStaff()
        => User.FindFirst("user_type")?.Value is "admin" or "coordinator";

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
