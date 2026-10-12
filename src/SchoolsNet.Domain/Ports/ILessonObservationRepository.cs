using SchoolsNet.Domain.Observe;

namespace SchoolsNet.Domain.Ports;

public interface ILessonObservationRepository
{
    Task<LessonObservation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LessonObservation>> ListAsync(
        Guid? improvementPriorityId,
        CancellationToken cancellationToken = default);

    Task AddAsync(LessonObservation observation, CancellationToken cancellationToken = default);
}
