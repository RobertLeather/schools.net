using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Reporting;

public sealed record ReportRunRecorded(Guid ReportRunId, string ReportId, string Format, Guid RunByUserId)
    : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
