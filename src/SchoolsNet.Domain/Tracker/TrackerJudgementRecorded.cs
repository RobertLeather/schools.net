using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Tracker;

public sealed record TrackerJudgementRecorded(
    Guid JudgementId,
    Guid PupilId,
    string Subject,
    string AcademicYear,
    string Term,
    string Source) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
