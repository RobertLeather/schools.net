using SchoolsNet.Domain.Transfers;

namespace SchoolsNet.Domain.Ports;

public interface ICtfImportRepository
{
    Task<CtfImport?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CtfImport>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(CtfImport import, CancellationToken cancellationToken = default);

    Task UpdateAsync(CtfImport import, CancellationToken cancellationToken = default);
}
