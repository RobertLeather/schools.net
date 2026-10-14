using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class LanguageRepository : ILanguageRepository
{
    private readonly PlatformDbContext _db;

    public LanguageRepository(PlatformDbContext db) => _db = db;

    public Task<Language?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Languages.FirstOrDefaultAsync(language => language.Id == id, cancellationToken);

    public Task<Language?> GetByNameAsync(
        Guid countryId,
        string name,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Task.FromResult<Language?>(null);
        }

        var normalised = name.Trim().ToLowerInvariant();
        return _db.Languages.FirstOrDefaultAsync(
            language => language.CountryId == countryId && language.Name.ToLower() == normalised,
            cancellationToken);
    }

    public Task<Language?> GetByCultureCodeAsync(
        Guid countryId,
        string cultureCode,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cultureCode))
        {
            return Task.FromResult<Language?>(null);
        }

        var normalised = cultureCode.Trim().ToLowerInvariant();
        return _db.Languages.FirstOrDefaultAsync(
            language => language.CountryId == countryId && language.CultureCode == normalised,
            cancellationToken);
    }

    public async Task<IReadOnlyList<Language>> ListByCountryIdAsync(
        Guid countryId,
        CancellationToken cancellationToken = default) =>
        await _db.Languages
            .Where(language => language.CountryId == countryId)
            .OrderBy(language => language.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Language>> ListAsync(CancellationToken cancellationToken = default) =>
        await _db.Languages
            .OrderBy(language => language.CountryId)
            .ThenBy(language => language.Name)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Language language, CancellationToken cancellationToken = default)
    {
        _db.Languages.Add(language);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Language language, CancellationToken cancellationToken = default)
    {
        _db.Languages.Update(language);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
