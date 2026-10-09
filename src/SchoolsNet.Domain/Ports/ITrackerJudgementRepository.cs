using SchoolsNet.Domain.Tracker;

namespace SchoolsNet.Domain.Ports;

public interface ITrackerJudgementRepository
{
    Task<TrackerJudgement?> GetByKeyAsync(
        Guid pupilId,
        string subject,
        string academicYear,
        string term,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TrackerJudgement>> ListAsync(
        string academicYear,
        string? term,
        IReadOnlyCollection<Guid>? pupilIds,
        CancellationToken cancellationToken = default);

    Task AddAsync(TrackerJudgement judgement, CancellationToken cancellationToken = default);

    Task UpdateAsync(TrackerJudgement judgement, CancellationToken cancellationToken = default);
}
