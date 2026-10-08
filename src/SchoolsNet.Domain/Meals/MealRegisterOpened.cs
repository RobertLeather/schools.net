using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Meals;

public sealed record MealRegisterOpened(Guid RegisterId, DateOnly ServiceDate) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
