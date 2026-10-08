using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Statutory;

public sealed record CensusReturnValidated(Guid ReturnId, int ErrorCount, int WarningCount) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
