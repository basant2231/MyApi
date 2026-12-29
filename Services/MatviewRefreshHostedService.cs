using Npgsql;

namespace MyApi.Services;

/// <summary>
/// Optional background worker executing `REFRESH MATERIALIZED VIEW CONCURRENTLY`
/// outside any transaction block using `ConnectionStrings:MaintenanceConnection`.
/// Disabled unless `MatviewRefresh:Enabled` is true and a maintenance owner connection is set.
/// </summary>
public sealed class MatviewRefreshHostedService : BackgroundService
{
    private static readonly string[] MaterializedViews =
    [
        "mv_user_reading_activity",
        "mv_season_category_rankings",
        "mv_governorate_competition_performance",
        "mv_evaluation_statistics",
        "mv_historical_season_results"
    ];

    private readonly IConfiguration _config;
    private readonly ILogger<MatviewRefreshHostedService> _logger;

    public MatviewRefreshHostedService(IConfiguration config, ILogger<MatviewRefreshHostedService> logger)
    {
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var enabled = bool.TryParse(_config["MatviewRefresh:Enabled"], out var parsed) && parsed;
        var connStr = _config.GetConnectionString("MaintenanceConnection");
        if (!enabled || string.IsNullOrWhiteSpace(connStr))
        {
            _logger.LogInformation("MatviewRefreshHostedService disabled (set MatviewRefresh:Enabled=true and ConnectionStrings:MaintenanceConnection to activate).");
            return;
        }

        var minutes = int.TryParse(_config["MatviewRefresh:IntervalMinutes"], out var m) && m >= 1 ? m : 15;
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(minutes));
        _logger.LogInformation("MatviewRefreshHostedService active (every {Minutes} min, CONCURRENTLY).", minutes);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var conn = new NpgsqlConnection(connStr);
                await conn.OpenAsync(stoppingToken);
                foreach (var view in MaterializedViews)
                {
                    await using var cmd = new NpgsqlCommand($"REFRESH MATERIALIZED VIEW CONCURRENTLY {view};", conn);
                    await cmd.ExecuteNonQueryAsync(stoppingToken);
                }
                _logger.LogInformation("Refreshed all {Count} materialized views concurrently.", MaterializedViews.Length);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Concurrent materialized view refresh failed.");
            }
        }
    }
}
