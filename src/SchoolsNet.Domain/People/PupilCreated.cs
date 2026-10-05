using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.People;

public sealed record PupilCreated(Guid PupilId, string GivenName, string FamilyName) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
