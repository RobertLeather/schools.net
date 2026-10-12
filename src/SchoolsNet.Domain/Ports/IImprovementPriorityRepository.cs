using SchoolsNet.Domain.Observe;

namespace SchoolsNet.Domain.Ports;

public interface IImprovementPriorityRepository
{
    Task<ImprovementPriority?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ImprovementPriority>> ListAsync(
        string? academicYear,
        CancellationToken cancellationToken = default);

    Task AddAsync(ImprovementPriority priority, CancellationToken cancellationToken = default);

    Task UpdateAsync(ImprovementPriority priority, CancellationToken cancellationToken = default);
}
