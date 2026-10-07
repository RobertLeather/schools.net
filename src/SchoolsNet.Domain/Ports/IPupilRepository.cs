using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Ports;

public interface IPupilRepository
{
    Task<Pupil?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Pupil?> GetByUpnAsync(string upn, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Pupil>> ListAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Pupil>> ListByIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default);

    Task AddAsync(Pupil pupil, CancellationToken cancellationToken = default);

    Task UpdateAsync(Pupil pupil, CancellationToken cancellationToken = default);

    Task AddContactLinkAsync(PupilContactLink link, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PupilContactLink>> GetContactLinksAsync(
        Guid pupilId,
        CancellationToken cancellationToken = default);
}
