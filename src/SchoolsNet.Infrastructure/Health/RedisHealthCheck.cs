using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace SchoolsNet.Infrastructure.Health;

public sealed class RedisHealthCheck : IHealthCheck
{
    private readonly IServiceProvider _services;

    public RedisHealthCheck(IServiceProvider services) => _services = services;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var redis = _services.GetService<IConnectionMultiplexer>();
            if (redis is null)
            {
                return HealthCheckResult.Unhealthy("Redis is not configured.");
            }

            var pong = await redis.GetDatabase().PingAsync();
            return HealthCheckResult.Healthy($"Redis ping {pong.TotalMilliseconds:0}ms.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Redis ping failed.", ex);
        }
    }
}
