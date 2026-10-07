using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Behaviour;

public sealed record BehaviourIncidentLogged(
    Guid IncidentId,
    string Category,
    DateTimeOffset IncidentOccurredAt) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
