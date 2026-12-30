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
[Tags("Institutions")]
[Produces("application/json")]
public class InstitutionsController : ControllerBase
{
    private readonly AppDbContext _db;

    public InstitutionsController(AppDbContext db) => _db = db;

    [HttpGet("institutions/types")]
    [OutputCache(PolicyName = "PublicReference60s")]
    [ProducesResponseType(typeof(ApiResponse<List<InstitutionType>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTypes()
        => Ok(ApiResponse<List<InstitutionType>>.Ok(
            await _db.InstitutionTypes.AsNoTracking().OrderBy(t => t.Id).ToListAsync()));

    [HttpGet("administrations")]
    [OutputCache(PolicyName = "PublicReference60s", VaryByQueryKeys = ["governorateId", "search"])]
    [ProducesResponseType(typeof(ApiResponse<List<EducationalAdministration>>), StatusCodes.Status200OK)]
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
    [ProducesResponseType(typeof(ApiResponse<InstitutionSearchPageDto>), StatusCodes.Status200OK)]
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
            .Select(i => new InstitutionSearchItemDto
            {
                Id = i.Id, Code = i.Code, Name = i.Name, FacultyName = i.FacultyName,
                Address = i.Address, IsVerified = i.IsVerified,
                GovernorateId = i.GovernorateId, AdministrationId = i.AdministrationId,
                InstitutionTypeId = i.InstitutionTypeId,
                TypeCode = i.InstitutionType.Code,
                TypeNameEn = i.InstitutionType.NameEn,
                TypeNameAr = i.InstitutionType.NameAr
            }).ToListAsync();

        return Ok(ApiResponse<InstitutionSearchPageDto>.Ok(new InstitutionSearchPageDto
        {
            Items = items, Page = page, PageSize = pageSize, TotalCount = total
        }));
    }

    [HttpGet("institutions/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<EducationalInstitution>), StatusCodes.Status200OK)]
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
    [ProducesResponseType(typeof(ApiResponse<UserProfile>), StatusCodes.Status200OK)]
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
        if (request.Bio is not null) user.Bio = request.Bio.Trim();
        if (request.ProfilePictureId.HasValue)
        {
            if (!await _db.Assets.AnyAsync(a => a.Id == request.ProfilePictureId.Value))
                return BadRequest(ApiResponse.Fail("Invalid profilePictureId."));
            user.ProfilePictureId = request.ProfilePictureId.Value;
        }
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
            Bio = user.Bio,
            ProfilePictureId = user.ProfilePictureId,
            PrimaryGovernorateId = user.PrimaryGovernorateId,
            PrimaryInstitutionId = user.PrimaryInstitutionId,
            EducationalStage = user.EducationalStage,
            AcademicGrade = user.AcademicGrade,
            DateOfBirth = user.DateOfBirth,
            TermsAcceptedAt = user.TermsAcceptedAt,
            TermsVersion = user.TermsVersion,
            Points = user.Points,
            TierLevel = user.TierLevel,
            LevelNumber = user.LevelNumber,
            CreatedAt = user.CreatedAt
        }, "Institutional profile updated."));
    }

    [Authorize]
    [HttpGet("profile/interests")]
    [ProducesResponseType(typeof(ApiResponse<List<CategoryResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyInterests()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var rows = await _db.UserInterests.AsNoTracking()
            .Include(f => f.Category)
            .Where(f => f.UserId == userId.Value)
            .OrderByDescending(f => f.Category.Priority).ThenBy(f => f.Category.SortOrder)
            .Select(f => new CategoryResponse
            {
                Id = f.Category.Id,
                ParentCategoryId = f.Category.ParentCategoryId,
                Name = f.Category.Name,
                Slug = f.Category.Slug,
                NameAr = f.Category.NameAr,
                NameEn = f.Category.NameEn,
                Description = f.Category.Description,
                RouteTarget = f.Category.RouteTarget,
                IsVisible = f.Category.IsVisible,
                Priority = f.Category.Priority,
                SortOrder = f.Category.SortOrder,
                IsFavorited = true
            }).ToListAsync();

        return Ok(ApiResponse<List<CategoryResponse>>.Ok(rows));
    }

    [Authorize]
    [HttpPut("profile/interests")]
    [ProducesResponseType(typeof(ApiResponse<List<CategoryResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SaveMyInterests([FromBody] UpdateUserInterestsRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var distinctIds = request.CategoryIds.Distinct().ToList();
        var validCategories = await _db.Categories.AsNoTracking()
            .Where(c => distinctIds.Contains(c.Id) && c.IsVisible)
            .ToListAsync();
        if (validCategories.Count != distinctIds.Count)
            return BadRequest(ApiResponse.Fail("One or more selected categories do not exist or are hidden."));

        await using var tx = await _db.Database.BeginTransactionAsync();
        var existing = await _db.UserInterests.Where(f => f.UserId == userId.Value).ToListAsync();
        _db.UserInterests.RemoveRange(existing);
        foreach (var catId in distinctIds)
        {
            _db.UserInterests.Add(new UserInterest
            {
                UserId = userId.Value,
                CategoryId = catId,
                CreatedAt = DateTime.UtcNow
            });
        }
        var user = await _db.Users.FindAsync(userId.Value);
        if (user is not null)
        {
            user.InterestsSkipped = false;
            if (user.SelectedCategoryId.HasValue)
                user.OnboardingCompletedAt ??= DateTime.UtcNow;
            user.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        var response = validCategories
            .OrderByDescending(c => c.Priority).ThenBy(c => c.SortOrder)
            .Select(c => new CategoryResponse
            {
                Id = c.Id,
                ParentCategoryId = c.ParentCategoryId,
                Name = c.Name,
                Slug = c.Slug,
                NameAr = c.NameAr,
                NameEn = c.NameEn,
                Description = c.Description,
                RouteTarget = c.RouteTarget,
                IsVisible = c.IsVisible,
                Priority = c.Priority,
                SortOrder = c.SortOrder,
                IsFavorited = true
            }).ToList();

        return Ok(ApiResponse<List<CategoryResponse>>.Ok(response, "Reading interests saved."));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
