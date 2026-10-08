using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Ports;

public interface ITenantRepository
{
    Task<Tenant?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Tenant?> GetBySlugAsync(TenantSlug slug, CancellationToken cancellationToken = default);

    Task<Tenant?> GetByDatabaseNameAsync(string databaseName, CancellationToken cancellationToken = default);

    Task AddAsync(Tenant tenant, CancellationToken cancellationToken = default);

    Task UpdateAsync(Tenant tenant, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Tenant>> ListByMatIdAsync(Guid matId, CancellationToken cancellationToken = default);
}
