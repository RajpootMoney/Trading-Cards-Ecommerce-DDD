using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using TradingCardCommerce.Infrastructure.Data;

namespace TradingCardCommerce.Infrastructure.HealthChecks;

/// <summary>
/// Health check for database connectivity.
/// Health checks are essential for monitoring application health in production.
/// This check verifies that the application can connect to the database.
/// </summary>
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<DatabaseHealthCheck> _logger;

    public DatabaseHealthCheck(
        ApplicationDbContext context,
        ILogger<DatabaseHealthCheck> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Attempt to execute a simple query to verify database connectivity
            var canConnect = await _context.Database.CanConnectAsync(cancellationToken);

            if (canConnect)
            {
                // Execute a simple query to ensure database is responsive
                await _context.Database.ExecuteSqlRawAsync("SELECT 1", cancellationToken);

                return HealthCheckResult.Healthy(
                    "Database is accessible and responsive.",
                    data: new Dictionary<string, object>
                    {
                        { "Database", "SQLite" },
                        { "Status", "Connected" }
                    });
            }

            return HealthCheckResult.Unhealthy("Database is not accessible.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database health check failed");
            return HealthCheckResult.Unhealthy(
                "Database health check failed.",
                ex,
                data: new Dictionary<string, object>
                {
                    { "Error", ex.Message }
                });
        }
    }
}

