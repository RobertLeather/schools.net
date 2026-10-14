using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Ports;

public interface ICountryRepository
{
    Task<Country?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Country?> GetByNameAsync(string name, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Country>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(Country country, CancellationToken cancellationToken = default);

    Task UpdateAsync(Country country, CancellationToken cancellationToken = default);
}
