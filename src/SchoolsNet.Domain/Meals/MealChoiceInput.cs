namespace SchoolsNet.Domain.Meals;

public sealed record MealChoiceInput(Guid PupilId, string Choice, string? Notes);
