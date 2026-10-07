using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Attendance;

public sealed record AttendanceRegisterOpened(
    Guid RegisterId,
    Guid TeachingGroupId,
    DateOnly SessionDate,
    string Session) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
