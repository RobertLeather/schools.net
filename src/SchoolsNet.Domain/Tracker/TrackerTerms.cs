namespace SchoolsNet.Domain.Tracker;

public static class TrackerTerms
{
    public const string Autumn = "autumn";
    public const string Spring = "spring";
    public const string Summer = "summer";

    public static readonly IReadOnlyList<string> All = [Autumn, Spring, Summer];

    public static bool IsValid(string term) =>
        All.Contains(Normalise(term), StringComparer.OrdinalIgnoreCase);

    public static string Normalise(string term)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            throw new ArgumentException("Term is required.", nameof(term));
        }

        return term.Trim().ToLowerInvariant() switch
        {
            "1" or "aut" or "autumn" => Autumn,
            "2" or "spr" or "spring" => Spring,
            "3" or "sum" or "summer" => Summer,
            var other => other
        };
    }
}
