namespace SchoolsNet.Domain.Tracker;

/// <summary>PT-03 / PT-04: formative teacher judgement or MIS statutory feed.</summary>
public static class TrackerSources
{
    public const string Formative = "formative";
    public const string Statutory = "statutory";

    public static readonly IReadOnlyList<string> All = [Formative, Statutory];

    public static bool IsValid(string source) =>
        All.Contains(Normalise(source), StringComparer.OrdinalIgnoreCase);

    public static string Normalise(string source)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            throw new ArgumentException("Source is required.", nameof(source));
        }

        return source.Trim().ToLowerInvariant();
    }
}
