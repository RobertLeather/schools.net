using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class SchoolYearRepository : ISchoolYearRepository
{
    private readonly PlatformDbContext _db;

    public SchoolYearRepository(PlatformDbContext db) => _db = db;

    public Task<SchoolYear?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.SchoolYears.FirstOrDefaultAsync(schoolYear => schoolYear.Id == id, cancellationToken);

    public Task<SchoolYear?> GetByNameAsync(
        Guid countryId,
        string name,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Task.FromResult<SchoolYear?>(null);
        }

        var normalised = name.Trim().ToLowerInvariant();
        return _db.SchoolYears.FirstOrDefaultAsync(
            schoolYear => schoolYear.CountryId == countryId && schoolYear.Name.ToLower() == normalised,
            cancellationToken);
    }

    public Task<SchoolYear?> GetBySequenceAsync(
        Guid countryId,
        int sequence,
        CancellationToken cancellationToken = default) =>
        _db.SchoolYears.FirstOrDefaultAsync(
            schoolYear => schoolYear.CountryId == countryId && schoolYear.Sequence == sequence,
            cancellationToken);

    public async Task<IReadOnlyList<SchoolYear>> ListByCountryIdAsync(
        Guid countryId,
        CancellationToken cancellationToken = default) =>
        await _db.SchoolYears
            .Where(schoolYear => schoolYear.CountryId == countryId)
            .OrderBy(schoolYear => schoolYear.Sequence)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SchoolYear>> ListAsync(CancellationToken cancellationToken = default) =>
        await _db.SchoolYears
            .OrderBy(schoolYear => schoolYear.CountryId)
            .ThenBy(schoolYear => schoolYear.Sequence)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(SchoolYear schoolYear, CancellationToken cancellationToken = default)
    {
        _db.SchoolYears.Add(schoolYear);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(SchoolYear schoolYear, CancellationToken cancellationToken = default)
    {
        _db.SchoolYears.Update(schoolYear);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
