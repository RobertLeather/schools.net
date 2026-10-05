namespace SchoolsNet.Domain.Common;

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
