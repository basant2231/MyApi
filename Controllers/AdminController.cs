using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Controllers;

[ApiController]
[Route("api/admin")]
[Tags("Admin")]
[Authorize]
[Produces("application/json")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminController(AppDbContext db) => _db = db;

    /// <summary>
    /// Live read-only discrepancy report across all 8 maintained database counters.
    /// </summary>
    [Authorize(Policy = "RequireCoordinatorOrAdmin")]
    [HttpGet("counters/check")]
    [ProducesResponseType(typeof(ApiResponse<List<CounterDiscrepancyRow>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckCounters()
    {
        var rows = new List<CounterDiscrepancyRow>();
        await _db.Database.OpenConnectionAsync(HttpContext.RequestAborted);
        try
        {
            var conn = _db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT counter_name, drifted_rows FROM check_counter_discrepancies() ORDER BY counter_name;";
            await using var reader = await cmd.ExecuteReaderAsync(HttpContext.RequestAborted);
            while (await reader.ReadAsync(HttpContext.RequestAborted))
            {
                rows.Add(new CounterDiscrepancyRow
                {
                    CounterName = reader.GetString(0),
                    DriftedRows = reader.GetInt64(1)
                });
            }
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }

        return Ok(ApiResponse<List<CounterDiscrepancyRow>>.Ok(rows));
    }

    /// <summary>
    /// Append-only audit log feed (admin-only).
    /// </summary>
    [Authorize(Policy = "RequireAdmin")]
    [HttpGet("audit-logs")]
    [ProducesResponseType(typeof(ApiResponse<List<AuditLogListItemDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAuditLogs([FromQuery] int limit = 50, [FromQuery] string? action = null)
    {
        limit = Math.Clamp(limit, 1, 200);
        var query = _db.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(a => a.Action == action.Trim().ToUpperInvariant());

        var logs = await query
            .OrderByDescending(a => a.CreatedAt)
            .Take(limit)
            .Select(a => new AuditLogListItemDto
            {
                Id = a.Id,
                ActorUserId = a.ActorUserId,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                NewValues = a.NewValues,
                IpAddress = a.IpAddress != null ? a.IpAddress.ToString() : null,
                UserAgent = a.UserAgent,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();

        return Ok(ApiResponse<List<AuditLogListItemDto>>.Ok(logs));
    }
}
