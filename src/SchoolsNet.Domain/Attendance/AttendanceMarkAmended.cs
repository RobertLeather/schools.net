using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Attendance;

public sealed record AttendanceMarkAmended(
    Guid RegisterId,
    Guid PupilId,
    string? PreviousCode,
    string NewCode,
    Guid AmendedByUserId) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
