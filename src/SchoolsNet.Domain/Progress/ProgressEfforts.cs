namespace SchoolsNet.Domain.Progress;

/// <summary>SECND-02: effort judgement recorded with an in-year grade.</summary>
public static class ProgressEfforts
{
    public const string Excellent = "excellent";
    public const string Good = "good";
    public const string RequiresImprovement = "requires_improvement";

    public static readonly IReadOnlyList<string> All = [Excellent, Good, RequiresImprovement];

    public static bool IsValid(string effort) =>
        All.Contains(Normalise(effort), StringComparer.Ordinal);

    public static string Normalise(string effort)
    {
        if (string.IsNullOrWhiteSpace(effort))
        {
            throw new ArgumentException("Effort is required.", nameof(effort));
        }

        var trimmed = effort.Trim().ToLowerInvariant().Replace(" ", "_").Replace("-", "_");
        return trimmed switch
        {
            "ri" or "requiresimprovement" => RequiresImprovement,
            _ => trimmed
        };
    }
}
