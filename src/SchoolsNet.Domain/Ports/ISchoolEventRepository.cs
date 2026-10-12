using SchoolsNet.Domain.Events;

namespace SchoolsNet.Domain.Ports;

public interface ISchoolEventRepository
{
    Task<SchoolEvent?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SchoolEvent>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(SchoolEvent schoolEvent, CancellationToken cancellationToken = default);

    Task UpdateAsync(SchoolEvent schoolEvent, CancellationToken cancellationToken = default);
}
