using Microsoft.Extensions.Diagnostics.HealthChecks;
using SchoolsNet.Infrastructure.Persistence;

namespace SchoolsNet.Infrastructure.Health;

public sealed class PlatformDbHealthCheck : IHealthCheck
{
    private readonly PlatformDbContext _db;

    public PlatformDbHealthCheck(PlatformDbContext db) => _db = db;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _db.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("Platform database is reachable.")
                : HealthCheckResult.Unhealthy("Platform database is not reachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Platform database check failed.", ex);
        }
    }
}
