namespace SchoolsNet.Domain.Tracker;

/// <summary>PT-01: primary subjects tracked in PASS Tracker.</summary>
public static class TrackerSubjects
{
    public const string Reading = "reading";
    public const string Writing = "writing";
    public const string Maths = "maths";
    public const string Phonics = "phonics";

    public static readonly IReadOnlyList<string> Core = [Reading, Writing, Maths];
    public static readonly IReadOnlyList<string> All = [Reading, Writing, Maths, Phonics];

    public static bool IsValid(string subject) =>
        All.Contains(Normalise(subject), StringComparer.OrdinalIgnoreCase);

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
            "english.reading" or "re" => Reading,
            "english.writing" or "wr" => Writing,
            "ph" => Phonics,
            _ => trimmed
        };
    }
}
