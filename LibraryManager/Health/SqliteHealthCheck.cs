using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.Sqlite;

namespace LibraryManager.Health;

public sealed class SqliteHealthCheck : IHealthCheck
{
    private readonly string _connectionString;

    public SqliteHealthCheck(IConfiguration cfg)
    {
        _connectionString = cfg.GetConnectionString("Default")
            ?? "Data Source=library.db";
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync(cancellationToken);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT 1;";
            _ = await cmd.ExecuteScalarAsync(cancellationToken);
            return HealthCheckResult.Healthy("SQLite reachable");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("SQLite check failed", ex);
        }
    }
}
