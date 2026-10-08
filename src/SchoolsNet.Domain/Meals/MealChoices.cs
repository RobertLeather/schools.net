namespace SchoolsNet.Domain.Meals;

/// <summary>MEAL-01 daily meal choice codes.</summary>
public static class MealChoices
{
    public const string Hot = "hot";
    public const string Packed = "packed";
    public const string None = "none";
    public const string Special = "special";

    public static readonly IReadOnlyList<string> All = [Hot, Packed, None, Special];

    public static bool IsValid(string choice) =>
        All.Contains(Normalise(choice), StringComparer.OrdinalIgnoreCase);

    public static string Normalise(string choice)
    {
        if (string.IsNullOrWhiteSpace(choice))
        {
            throw new ArgumentException("Meal choice is required.", nameof(choice));
        }

        return choice.Trim().ToLowerInvariant();
    }
}
