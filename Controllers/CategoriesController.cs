using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;

namespace MyApi.Controllers;

[ApiController]
[Route("api/categories")]
[Tags("Categories")]
[Produces("application/json")]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _service;
    private readonly IValidator<CreateCategoryRequest> _createValidator;
    private readonly IValidator<UpdateCategoryRequest> _updateValidator;

    public CategoriesController(
        ICategoryService service,
        IValidator<CreateCategoryRequest> createValidator,
        IValidator<UpdateCategoryRequest> updateValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<CategoryResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] bool visibleOnly = true)
        => Ok(ApiResponse<List<CategoryResponse>>.Ok(await _service.GetCategoriesAsync(visibleOnly, GetUserId())));

    [HttpGet("tree")]
    [ProducesResponseType(typeof(ApiResponse<List<CategoryTreeResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTree([FromQuery] bool visibleOnly = true)
        => Ok(ApiResponse<List<CategoryTreeResponse>>.Ok(await _service.GetTreeAsync(visibleOnly, GetUserId())));

    [HttpGet("{id:long}/tree")]
    [ProducesResponseType(typeof(ApiResponse<CategoryTreeResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSubtree(long id)
    {
        try
        {
            return Ok(ApiResponse<CategoryTreeResponse>.Ok(await _service.GetSubtreeAsync(id, GetUserId())));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Category not found.", 404));
        }
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request)
    {
        var validation = await _createValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        try
        {
            var created = await _service.CreateAsync(request);
            return StatusCode(201, ApiResponse<CategoryResponse>.Created(created, "Category created."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, 404));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateCategoryRequest request)
    {
        var validation = await _updateValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", 400, validation.Errors.Select(e => e.ErrorMessage).ToList()));

        try
        {
            return Ok(ApiResponse<CategoryResponse>.Ok(await _service.UpdateAsync(id, request), "Category updated."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, 404));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(long id)
    {
        try
        {
            await _service.DeleteAsync(id);
            return Ok(ApiResponse.Ok("Category deleted."));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Category not found.", 404));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }
    }

    [Authorize]
    [HttpPost("{id:long}/favorite")]
    [ProducesResponseType(typeof(ApiResponse<CategoryFavoriteToggleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ToggleFavorite(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        try
        {
            var isFav = await _service.ToggleFavoriteAsync(id, userId.Value);
            return Ok(ApiResponse<CategoryFavoriteToggleDto>.Ok(
                new CategoryFavoriteToggleDto { CategoryId = id, IsFavorited = isFav },
                isFav ? "Category added to favorites." : "Category removed from favorites."));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse.Fail("Category not found.", 404));
        }
    }

    [Authorize]
    [HttpGet("my/favorites")]
    [ProducesResponseType(typeof(ApiResponse<List<CategoryResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyFavorites()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        return Ok(ApiResponse<List<CategoryResponse>>.Ok(await _service.GetFavoritesAsync(userId.Value)));
    }

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
