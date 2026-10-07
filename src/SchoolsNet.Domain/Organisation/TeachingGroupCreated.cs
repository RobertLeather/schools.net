using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Organisation;

public sealed record TeachingGroupCreated(Guid TeachingGroupId, string Name, string GroupType) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
