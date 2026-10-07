using SchoolsNet.Domain.Behaviour;

namespace SchoolsNet.Domain.Ports;

public interface IBehaviourIncidentRepository
{
    Task<BehaviourIncident?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BehaviourIncident>> ListAsync(
        DateOnly? from,
        DateOnly? to,
        string? category,
        string? status,
        Guid? pupilId,
        CancellationToken cancellationToken = default);

    Task AddAsync(BehaviourIncident incident, CancellationToken cancellationToken = default);

    Task UpdateAsync(BehaviourIncident incident, CancellationToken cancellationToken = default);
}
