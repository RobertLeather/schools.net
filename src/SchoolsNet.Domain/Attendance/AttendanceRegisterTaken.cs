using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Attendance;

public sealed record AttendanceRegisterTaken(Guid RegisterId, int MarkCount) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
