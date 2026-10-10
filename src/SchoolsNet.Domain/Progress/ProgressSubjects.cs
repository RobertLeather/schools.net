namespace SchoolsNet.Domain.Progress;

/// <summary>SECND-02: subjects tracked in-year for secondary pupils.</summary>
public static class ProgressSubjects
{
    public const string English = "english";
    public const string Maths = "maths";
    public const string Science = "science";
    public const string History = "history";
    public const string Geography = "geography";
    public const string Computing = "computing";
    public const string Languages = "languages";

    public static readonly IReadOnlyList<string> Core = [English, Maths, Science];

    public static readonly IReadOnlyList<string> All =
        [English, Maths, Science, History, Geography, Computing, Languages];

    public static bool IsValid(string subject)
    {
        if (string.IsNullOrWhiteSpace(subject))
        {
            return false;
        }

        return All.Contains(Normalise(subject), StringComparer.Ordinal);
    }

    public static string Normalise(string subject)
    {
        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new ArgumentException("Subject is required.", nameof(subject));
        }

        var trimmed = subject.Trim().ToLowerInvariant();
        return trimmed switch
        {
            "mathematics" or "math" or "ma" => Maths,
            "en" or "english language" or "english literature" => English,
            "sci" or "combined science" => Science,
            "hi" => History,
            "gg" or "geog" => Geography,
            "cs" or "computer science" => Computing,
            "mfl" or "french" or "spanish" or "german" => Languages,
            _ => trimmed
        };
    }
}
