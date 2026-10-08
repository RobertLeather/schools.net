using SchoolsNet.Domain.Transfers;

namespace SchoolsNet.Domain.Ports;

public interface ICtfExportRepository
{
    Task<CtfExport?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CtfExport>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(CtfExport export, CancellationToken cancellationToken = default);
}
