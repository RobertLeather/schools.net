using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Identity;

public sealed record InviteAccepted(Guid InviteId, string Email, Guid RoleId) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
