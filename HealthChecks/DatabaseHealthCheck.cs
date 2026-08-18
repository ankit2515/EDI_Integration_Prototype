using Microsoft.Extensions.Diagnostics.HealthChecks;
using EDI_Integration_Prototype.Data;
using Microsoft.EntityFrameworkCore;

namespace EDI_Integration_Prototype.HealthChecks
{
    public class DatabaseHealthCheck : IHealthCheck
    {
        private readonly AppDbContext _context;
        private readonly ILogger<DatabaseHealthCheck> _logger;

        public DatabaseHealthCheck(AppDbContext context, ILogger<DatabaseHealthCheck> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken=default)
        {
            try
            {
                var canConnect = await _context.Database.CanConnectAsync(cancellationToken);

                if (canConnect) 
                {
                    await _context.Database.ExecuteSqlRawAsync("SELECT 1", cancellationToken);

                    _logger.LogInformation("Database health check succeeded");
                    return HealthCheckResult.Healthy("Database is up and responsiv");
                }

                _logger.LogWarning("Database Health check failed: Could not connect");

                return HealthCheckResult.Unhealthy("Could not connect to the database");
            }
            catch (Exception ex) 
            {
                _logger.LogError(ex, "Database Health check failed.");
                return HealthCheckResult.Unhealthy("Database is Unavailable", ex);
            }
        }
    }
}

/*
 It verifies whether the database is reachable and responsive by:

    -Trying to connect (CanConnectAsync)

    -Running a simple query (SELECT 1)

    -Logging the result (success, warning, or error)

    -Returning a HealthCheckResult (Healthy or Unhealthy)

=> This code continuously checks if your database is alive and responsive, 
and reports its health status for monitoring and diagnostics.
 */