using SchoolsNet.Domain.Transfers;

namespace SchoolsNet.Domain.Ports;

public interface IS2STransferRepository
{
    Task<IReadOnlyList<S2STransfer>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(S2STransfer transfer, CancellationToken cancellationToken = default);
}
