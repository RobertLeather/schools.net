using SchoolsNet.Domain.Communicate;

namespace SchoolsNet.Domain.Ports;

public interface ICustomRecipientListRepository
{
    Task<CustomRecipientList?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomRecipientList>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(CustomRecipientList list, CancellationToken cancellationToken = default);

    Task UpdateAsync(CustomRecipientList list, CancellationToken cancellationToken = default);
}
