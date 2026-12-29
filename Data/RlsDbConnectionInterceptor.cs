using System.Data;
using System.Data.Common;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace MyApi.Data;

/// <summary>
/// Sets PostgreSQL session context (`app.current_user_id`, `app.current_user_type`,
/// `app.auth_flow`) whenever EF Core opens a pooled connection so FORCE RLS policies
/// always fail closed and match the authenticated HTTP user.
/// </summary>
public sealed class RlsDbConnectionInterceptor : DbConnectionInterceptor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public RlsDbConnectionInterceptor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = BuildContextCommand(connection);
        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await using var command = BuildContextCommand(connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private DbCommand BuildContextCommand(DbConnection connection)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userId = user?.Identity?.IsAuthenticated == true
            ? user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty
            : string.Empty;
        var userType = user?.Identity?.IsAuthenticated == true
            ? user.FindFirst("user_type")?.Value
              ?? user.FindFirst(ClaimTypes.Role)?.Value
              ?? string.Empty
            : string.Empty;

        var command = connection.CreateCommand();
        command.CommandType = CommandType.Text;
        command.CommandText =
            "SELECT " +
            "set_config('app.current_user_id', @uid, false), " +
            "set_config('app.current_user_type', @utype, false), " +
            "set_config('app.auth_flow', 'false', false);";

        var uidParam = command.CreateParameter();
        uidParam.ParameterName = "@uid";
        uidParam.Value = userId;
        command.Parameters.Add(uidParam);

        var utypeParam = command.CreateParameter();
        utypeParam.ParameterName = "@utype";
        utypeParam.Value = userType;
        command.Parameters.Add(utypeParam);

        return command;
    }
}
