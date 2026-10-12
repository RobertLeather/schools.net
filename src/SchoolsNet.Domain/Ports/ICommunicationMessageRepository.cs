using SchoolsNet.Domain.Communicate;

namespace SchoolsNet.Domain.Ports;

public interface ICommunicationMessageRepository
{
    Task<CommunicationMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CommunicationMessage>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(CommunicationMessage message, CancellationToken cancellationToken = default);

    Task UpdateAsync(CommunicationMessage message, CancellationToken cancellationToken = default);
}
