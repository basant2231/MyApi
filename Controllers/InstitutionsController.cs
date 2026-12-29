using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Controllers;

[ApiController]
[Route("api")]
[Produces("application/json")]
public class InstitutionsController : ControllerBase
{
    private readonly AppDbContext _db;

    public InstitutionsController(AppDbContext db) => _db = db;

    [HttpGet("institutions/types")]
    [OutputCache(PolicyName = "PublicReference60s")]
    public async Task<IActionResult> GetTypes()
        => Ok(ApiResponse<List<InstitutionType>>.Ok(
            await _db.InstitutionTypes.AsNoTracking().OrderBy(t => t.Id).ToListAsync()));

    [HttpGet("administrations")]
    [OutputCache(PolicyName = "PublicReference60s", VaryByQueryKeys = ["governorateId", "search"])]
    public async Task<IActionResult> GetAdministrations([FromQuery] long? governorateId = null, [FromQuery] string? search = null)
    {
        var query = _db.EducationalAdministrations.AsNoTracking().AsQueryable();
        if (governorateId.HasValue) query = query.Where(a => a.GovernorateId == governorateId.Value);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(a => EF.Functions.ILike(a.Name, $"%{search.Trim()}%"));

        var items = await query.OrderBy(a => a.Name).ToListAsync();
        return Ok(ApiResponse<List<EducationalAdministration>>.Ok(items));
    }

    [HttpGet("institutions")]
    public async Task<IActionResult> Search(
        [FromQuery] long? governorateId = null,
        [FromQuery] long? administrationId = null,
        [FromQuery] long? typeId = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.EducationalInstitutions.AsNoTracking()
            .Include(i => i.InstitutionType)
            .AsQueryable();

        if (governorateId.HasValue) query = query.Where(i => i.GovernorateId == governorateId.Value);
        if (administrationId.HasValue) query = query.Where(i => i.AdministrationId == administrationId.Value);
        if (typeId.HasValue) query = query.Where(i => i.InstitutionTypeId == typeId.Value);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(i => EF.Functions.ILike(i.Name, $"%{search.Trim()}%"));

        var total = await query.CountAsync();
        var items = await query.OrderBy(i => i.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(i => new
            {
                i.Id, i.Code, i.Name, i.FacultyName, i.Address, i.IsVerified,
                i.GovernorateId, i.AdministrationId, i.InstitutionTypeId,
                TypeCode = i.InstitutionType.Code,
                TypeNameEn = i.InstitutionType.NameEn,
                TypeNameAr = i.InstitutionType.NameAr
            }).ToListAsync();

        return Ok(ApiResponse<object>.Ok(new { items, page, pageSize, totalCount = total }));
    }

    [HttpGet("institutions/{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var item = await _db.EducationalInstitutions.AsNoTracking()
            .Include(i => i.InstitutionType)
            .FirstOrDefaultAsync(i => i.Id == id);
        if (item is null) return NotFound(ApiResponse.Fail("Institution not found.", 404));
        return Ok(ApiResponse<EducationalInstitution>.Ok(item));
    }

    [Authorize]
    [HttpPut("profile/institutional")]
    public async Task<IActionResult> LinkInstitutionalProfile([FromBody] UpdateInstitutionalProfileRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var user = await _db.Users.FindAsync(userId.Value);
        if (user is null) return NotFound(ApiResponse.Fail("User not found.", 404));

        if (request.PrimaryGovernorateId.HasValue &&
            !await _db.Governorates.AnyAsync(g => g.Id == request.PrimaryGovernorateId.Value))
            return BadRequest(ApiResponse.Fail("Invalid primaryGovernorateId."));

        if (request.PrimaryInstitutionId.HasValue)
        {
            var inst = await _db.EducationalInstitutions.FindAsync(request.PrimaryInstitutionId.Value);
            if (inst is null) return BadRequest(ApiResponse.Fail("Invalid primaryInstitutionId."));
            if (request.PrimaryGovernorateId.HasValue && inst.GovernorateId != request.PrimaryGovernorateId.Value)
                return BadRequest(ApiResponse.Fail("Institution does not belong to the selected governorate."));
            user.PrimaryGovernorateId = inst.GovernorateId;
            user.PrimaryInstitutionId = inst.Id;
        }
        else if (request.PrimaryGovernorateId.HasValue)
        {
            user.PrimaryGovernorateId = request.PrimaryGovernorateId.Value;
        }

        if (request.FullName is not null) user.FullName = request.FullName.Trim();
        if (request.Phone is not null) user.Phone = request.Phone.Trim();
        if (request.EducationalStage is not null) user.EducationalStage = request.EducationalStage.Trim();
        if (request.AcademicGrade is not null) user.AcademicGrade = request.AcademicGrade.Trim();
        if (request.DateOfBirth.HasValue) user.DateOfBirth = request.DateOfBirth;
        user.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(ApiResponse<UserProfile>.Ok(new UserProfile
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            UserType = user.UserType,
            FullName = user.FullName,
            PrimaryGovernorateId = user.PrimaryGovernorateId,
            PrimaryInstitutionId = user.PrimaryInstitutionId,
            EducationalStage = user.EducationalStage,
            AcademicGrade = user.AcademicGrade,
            DateOfBirth = user.DateOfBirth,
            Points = user.Points,
            TierLevel = user.TierLevel,
            LevelNumber = user.LevelNumber,
            CreatedAt = user.CreatedAt
        }, "Institutional profile updated."));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
