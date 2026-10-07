using SchoolsNet.Domain.Safeguarding;

namespace SchoolsNet.Domain.Ports;

public interface ISafeguardingConcernRepository
{
    Task<SafeguardingConcern?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SafeguardingConcern>> ListForPupilAsync(
        Guid pupilId,
        CancellationToken cancellationToken = default);

    Task AddAsync(SafeguardingConcern concern, CancellationToken cancellationToken = default);

    Task UpdateAsync(SafeguardingConcern concern, CancellationToken cancellationToken = default);
}
