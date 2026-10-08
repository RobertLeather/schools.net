using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Meals;

public sealed record MealEligibilityUpdated(Guid PupilId, string Status, string DefaultChoice) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
