namespace SchoolsNet.Domain.Tracker;

/// <summary>PT-01 / PT-02: teacher and statutory outcomes against expected standard.</summary>
public static class TrackerOutcomes
{
    public const string Below = "below";
    public const string WorkingTowards = "working_towards";
    public const string Expected = "expected";
    public const string GreaterDepth = "greater_depth";

    public static readonly IReadOnlyList<string> All = [Below, WorkingTowards, Expected, GreaterDepth];

    public static bool IsValid(string outcome) =>
        All.Contains(Normalise(outcome), StringComparer.OrdinalIgnoreCase);

    public static bool IsBelowExpected(string outcome)
    {
        var normalised = Normalise(outcome);
        return normalised is Below or WorkingTowards;
    }

    public static string Normalise(string outcome)
    {
        if (string.IsNullOrWhiteSpace(outcome))
        {
            throw new ArgumentException("Outcome is required.", nameof(outcome));
        }

        return outcome.Trim().ToLowerInvariant() switch
        {
            "gds" or "gd" or "exceeding" or "exc" or "greater-depth" => GreaterDepth,
            "exs" or "exp" or "expected" or "wa" or "at" or "as" => Expected,
            "wts" or "wt" or "working-towards" or "emerging" or "emg" => WorkingTowards,
            "hnm" or "blw" or "below" or "pk1" or "pk2" or "pk3" or "pk4" or "em" => Below,
            var other => other
        };
    }
}
