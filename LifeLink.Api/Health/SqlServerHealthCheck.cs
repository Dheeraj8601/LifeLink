using LifeLink.Infrastructure.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LifeLink.Api.Health;

public sealed class SqlServerHealthCheck : IHealthCheck
{
    private readonly LifeLinkDbContext _dbContext;

    public SqlServerHealthCheck(LifeLinkDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(
                cancellationToken);

            if (canConnect)
            {
                return HealthCheckResult.Healthy(
                    "SQL Server connection is healthy.");
            }

            return HealthCheckResult.Unhealthy(
                "Unable to connect to SQL Server.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy(
                "SQL Server health check failed.",
                exception);
        }
    }
}