using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Tracker;

public sealed record TrackerJudgementUpdated(
    Guid JudgementId,
    Guid PupilId,
    string Subject,
    string Outcome,
    string Source) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
