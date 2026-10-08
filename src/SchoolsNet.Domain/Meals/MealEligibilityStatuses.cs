namespace SchoolsNet.Domain.Meals;

/// <summary>MEAL-02 FSM and kitchen eligibility markers.</summary>
public static class MealEligibilityStatuses
{
    public const string Fsm = "fsm";
    public const string UniversalInfant = "uifsm";
    public const string Paid = "paid";
    public const string None = "none";

    public static readonly IReadOnlyList<string> All = [Fsm, UniversalInfant, Paid, None];

    public static bool IsValid(string status) =>
        All.Contains(Normalise(status), StringComparer.OrdinalIgnoreCase);

    public static string Normalise(string status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            throw new ArgumentException("Eligibility status is required.", nameof(status));
        }

        return status.Trim().ToLowerInvariant();
    }

    public static bool CountsAsFree(string status)
    {
        var normalised = Normalise(status);
        return normalised is Fsm or UniversalInfant;
    }
}
