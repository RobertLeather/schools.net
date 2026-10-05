using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Identity;

public sealed record UserAccountCreated(Guid UserId, string Email) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
