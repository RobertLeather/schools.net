using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Statutory;

public sealed record CensusReturnSubmitted(Guid ReturnId, string ReturnType) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
