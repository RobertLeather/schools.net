using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Meals;

public sealed record MealRegisterTaken(Guid RegisterId, int ChoiceCount) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
