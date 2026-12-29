using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Controllers;

[ApiController]
[Route("api/admin")]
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
    public async Task<IActionResult> CheckCounters()
    {
        var rows = new List<CounterDiscrepancyRow>();
        var conn = _db.Database.GetDbConnection();
        var shouldClose = conn.State != System.Data.ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync();
        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT counter_name, drifted_rows FROM check_counter_discrepancies() ORDER BY counter_name;";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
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
            if (shouldClose) await conn.CloseAsync();
        }

        return Ok(ApiResponse<List<CounterDiscrepancyRow>>.Ok(rows));
    }

    /// <summary>
    /// Append-only audit log feed (admin-only).
    /// </summary>
    [Authorize(Policy = "RequireAdmin")]
    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs([FromQuery] int limit = 50, [FromQuery] string? action = null)
    {
        limit = Math.Clamp(limit, 1, 200);
        var query = _db.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(a => a.Action == action.Trim().ToUpperInvariant());

        var logs = await query
            .OrderByDescending(a => a.CreatedAt)
            .Take(limit)
            .Select(a => new
            {
                a.Id,
                a.ActorUserId,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.NewValues,
                IpAddress = a.IpAddress != null ? a.IpAddress.ToString() : null,
                a.UserAgent,
                a.CreatedAt
            })
            .ToListAsync();

        return Ok(ApiResponse<object>.Ok(logs));
    }
}
