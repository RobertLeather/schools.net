using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Statutory;

public sealed record CensusReturnCollected(Guid ReturnId, string ReturnType, int MemberCount) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
