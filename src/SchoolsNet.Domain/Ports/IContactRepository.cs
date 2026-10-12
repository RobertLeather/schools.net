using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Ports;

public interface IContactRepository
{
    Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Contact>> ListAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Contact>> GetByIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PupilContactLink>> ListPupilLinksAsync(CancellationToken cancellationToken = default);

    Task AddAsync(Contact contact, CancellationToken cancellationToken = default);

    Task UpdateAsync(Contact contact, CancellationToken cancellationToken = default);
}
