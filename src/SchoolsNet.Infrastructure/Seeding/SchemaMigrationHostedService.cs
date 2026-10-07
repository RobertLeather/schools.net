using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Infrastructure.Persistence;

namespace SchoolsNet.Infrastructure.Seeding;

/// <summary>
/// Applies platform catalog migrations, then school-schema migrations to every
/// tenant database registered in the catalog.
/// </summary>
public sealed class SchemaMigrationHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SchemaMigrationHostedService> _logger;

    public SchemaMigrationHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<SchemaMigrationHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var platformDb = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        await SchemaMigrator.ApplyAsync(platformDb, legacyTableName: "tenants", _logger, cancellationToken);
        _logger.LogInformation("Platform catalog schema migrations applied.");

        var tenants = await scope.ServiceProvider.GetRequiredService<ITenantRepository>()
            .ListAsync(cancellationToken);
        var provisioner = scope.ServiceProvider.GetRequiredService<ISchoolDbProvisioner>();

        foreach (var tenant in tenants)
        {
            await provisioner.MigrateSchoolSchemaAsync(tenant.DatabaseName, cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
