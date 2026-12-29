using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using Npgsql;
using NpgsqlTypes;

namespace MyApi.Services;

public interface IAuditService
{
    Task LogAsync(
        long? actorUserId,
        string action,
        string entityType,
        string entityId,
        object? newValues = null,
        string? ipAddress = null,
        string? userAgent = null);
}

/// <summary>
/// Append-only audit writer calling PostgreSQL `SECURITY DEFINER` function `append_audit_log(...)`.
/// Keeps `audit_logs` SELECT RLS strictly restricted to staff/admin (never leaks on INSERT ... RETURNING).
/// Never pass plaintext passwords, JWTs, NRP codes, or MFA secrets in `newValues`.
/// </summary>
public sealed class AuditService : IAuditService
{
    private readonly AppDbContext _db;

    public AuditService(AppDbContext db) => _db = db;

    public async Task LogAsync(
        long? actorUserId,
        string action,
        string entityType,
        string entityId,
        object? newValues = null,
        string? ipAddress = null,
        string? userAgent = null)
    {
        var actionTrimmed = action.Length > 80 ? action[..80] : action;
        var entityTypeTrimmed = entityType.Length > 60 ? entityType[..60] : entityType;
        var entityIdTrimmed = entityId.Length > 64 ? entityId[..64] : entityId;
        var json = newValues is null ? null : JsonSerializer.Serialize(newValues);
        var ip = IPAddress.TryParse(ipAddress, out var parsed) ? parsed : null;
        var ua = userAgent is { Length: > 256 } ? userAgent[..256] : userAgent;

        await _db.Database.ExecuteSqlRawAsync(
            "SELECT append_audit_log(@actor, @action, @etype, @eid, @vals, @ip, @ua);",
            new NpgsqlParameter("@actor", NpgsqlDbType.Bigint) { Value = (object?)actorUserId ?? DBNull.Value },
            new NpgsqlParameter("@action", NpgsqlDbType.Varchar) { Value = actionTrimmed },
            new NpgsqlParameter("@etype", NpgsqlDbType.Varchar) { Value = entityTypeTrimmed },
            new NpgsqlParameter("@eid", NpgsqlDbType.Varchar) { Value = entityIdTrimmed },
            new NpgsqlParameter("@vals", NpgsqlDbType.Jsonb) { Value = (object?)json ?? DBNull.Value },
            new NpgsqlParameter("@ip", NpgsqlDbType.Inet) { Value = (object?)ip ?? DBNull.Value },
            new NpgsqlParameter("@ua", NpgsqlDbType.Varchar) { Value = (object?)ua ?? DBNull.Value });
    }
}
