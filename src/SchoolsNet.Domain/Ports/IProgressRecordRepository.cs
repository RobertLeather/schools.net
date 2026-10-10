using SchoolsNet.Domain.Progress;

namespace SchoolsNet.Domain.Ports;

public interface IProgressRecordRepository
{
    Task<ProgressRecord?> GetByKeyAsync(
        Guid pupilId,
        string subject,
        string academicYear,
        string checkpoint,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProgressRecord>> ListAsync(
        string academicYear,
        string? checkpoint,
        IReadOnlyCollection<Guid>? pupilIds,
        CancellationToken cancellationToken = default);

    Task AddAsync(ProgressRecord record, CancellationToken cancellationToken = default);

    Task UpdateAsync(ProgressRecord record, CancellationToken cancellationToken = default);
}
