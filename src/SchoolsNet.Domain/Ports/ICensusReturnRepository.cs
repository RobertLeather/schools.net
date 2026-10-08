using SchoolsNet.Domain.Statutory;

namespace SchoolsNet.Domain.Ports;

public interface ICensusReturnRepository
{
    Task<CensusReturn?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CensusReturn>> ListAsync(string? returnType, CancellationToken cancellationToken = default);

    Task AddAsync(CensusReturn censusReturn, CancellationToken cancellationToken = default);

    Task UpdateAsync(CensusReturn censusReturn, CancellationToken cancellationToken = default);
}
