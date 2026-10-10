using SchoolsNet.Domain.Exams;

namespace SchoolsNet.Domain.Ports;

public interface IExamEntryRepository
{
    Task<ExamEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ExamEntry?> GetByKeyAsync(
        Guid pupilId,
        string qualification,
        string subject,
        string series,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExamEntry>> ListAsync(string? series, CancellationToken cancellationToken = default);

    Task AddAsync(ExamEntry entry, CancellationToken cancellationToken = default);

    Task UpdateAsync(ExamEntry entry, CancellationToken cancellationToken = default);
}
