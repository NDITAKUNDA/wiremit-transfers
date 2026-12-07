using api.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace api.Classes;

public class DatabaseHealthCheck(TransferRepository repo) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await repo.CanConnectAsync() ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("Database is unreachable");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database is unreachable", ex);
        }
    }
}
