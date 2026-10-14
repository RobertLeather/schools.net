using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class CountryRepository : ICountryRepository
{
    private readonly PlatformDbContext _db;

    public CountryRepository(PlatformDbContext db) => _db = db;

    public Task<Country?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Countries.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Country?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Task.FromResult<Country?>(null);
        }

        var normalised = name.Trim().ToLowerInvariant();
        return _db.Countries.FirstOrDefaultAsync(c => c.Name.ToLower() == normalised, cancellationToken);
    }

    public async Task<IReadOnlyList<Country>> ListAsync(CancellationToken cancellationToken = default) =>
        await _db.Countries.OrderBy(c => c.Name).ToListAsync(cancellationToken);

    public async Task AddAsync(Country country, CancellationToken cancellationToken = default)
    {
        _db.Countries.Add(country);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Country country, CancellationToken cancellationToken = default)
    {
        _db.Countries.Update(country);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
