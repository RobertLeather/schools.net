using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Ports;

public interface ILanguageRepository
{
    Task<Language?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Language?> GetByNameAsync(
        Guid countryId,
        string name,
        CancellationToken cancellationToken = default);

    Task<Language?> GetByCultureCodeAsync(
        Guid countryId,
        string cultureCode,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Language>> ListByCountryIdAsync(
        Guid countryId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Language>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(Language language, CancellationToken cancellationToken = default);

    Task UpdateAsync(Language language, CancellationToken cancellationToken = default);
}
