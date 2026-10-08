using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Statutory;

public sealed record CensusFieldOverridden(
    Guid ReturnId,
    Guid MemberId,
    string FieldName,
    string? PreviousValue,
    string? OverrideValue,
    Guid UserId) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
