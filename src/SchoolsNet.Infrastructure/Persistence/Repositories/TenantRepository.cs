using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class TenantRepository : ITenantRepository
{
    private readonly PlatformDbContext _db;

    public TenantRepository(PlatformDbContext db) => _db = db;

    public Task<Tenant?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Tenants.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<Tenant?> GetBySlugAsync(TenantSlug slug, CancellationToken cancellationToken = default) =>
        _db.Tenants.FirstOrDefaultAsync(t => t.Slug == slug, cancellationToken);

    public Task<Tenant?> GetByDatabaseNameAsync(string databaseName, CancellationToken cancellationToken = default)
    {
        var normalised = databaseName.Trim().ToLowerInvariant();
        return _db.Tenants.FirstOrDefaultAsync(t => t.DatabaseName == normalised, cancellationToken);
    }

    public async Task AddAsync(Tenant tenant, CancellationToken cancellationToken = default)
    {
        _db.Tenants.Add(tenant);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Tenant tenant, CancellationToken cancellationToken = default)
    {
        _db.Tenants.Update(tenant);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken = default) =>
        await _db.Tenants.OrderBy(t => t.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Tenant>> ListByMatIdAsync(Guid matId, CancellationToken cancellationToken = default) =>
        await _db.Tenants
            .Where(t => t.MatId == matId)
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);
}
