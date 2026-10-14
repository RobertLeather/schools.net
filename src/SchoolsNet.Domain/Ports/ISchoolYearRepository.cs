using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Ports;

public interface ISchoolYearRepository
{
    Task<SchoolYear?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SchoolYear?> GetByNameAsync(
        Guid countryId,
        string name,
        CancellationToken cancellationToken = default);

    Task<SchoolYear?> GetBySequenceAsync(
        Guid countryId,
        int sequence,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SchoolYear>> ListByCountryIdAsync(
        Guid countryId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SchoolYear>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(SchoolYear schoolYear, CancellationToken cancellationToken = default);

    Task UpdateAsync(SchoolYear schoolYear, CancellationToken cancellationToken = default);
}
