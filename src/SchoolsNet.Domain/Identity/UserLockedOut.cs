using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Identity;

public sealed record UserLockedOut(Guid UserId, DateTimeOffset LockoutEnd) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
