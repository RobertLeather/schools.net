namespace SchoolsNet.Domain.Progress;

/// <summary>SECND-02: GCSE-style grades for KS3–KS4 and A-level grades for KS5.</summary>
public static class ProgressGrades
{
    public static readonly IReadOnlyList<string> Gcse = ["9", "8", "7", "6", "5", "4", "3", "2", "1", "u"];
    public static readonly IReadOnlyList<string> ALevel = ["a*", "a", "b", "c", "d", "e", "u"];

    public static IReadOnlyList<string> ForKeyStage(string keyStage)
    {
        var normalised = SecondaryKeyStages.Normalise(keyStage);
        if (!SecondaryKeyStages.IsValid(normalised))
        {
            throw new ArgumentException("Key stage is not recognised.", nameof(keyStage));
        }

        return normalised == SecondaryKeyStages.KeyStage5 ? ALevel : Gcse;
    }

    public static bool IsValid(string keyStage, string grade)
    {
        if (string.IsNullOrWhiteSpace(grade) || string.IsNullOrWhiteSpace(keyStage))
        {
            return false;
        }

        if (!SecondaryKeyStages.IsValid(keyStage))
        {
            return false;
        }

        return ForKeyStage(keyStage).Contains(Normalise(grade), StringComparer.Ordinal);
    }

    public static string Normalise(string grade)
    {
        if (string.IsNullOrWhiteSpace(grade))
        {
            throw new ArgumentException("Grade is required.", nameof(grade));
        }

        var trimmed = grade.Trim().ToLowerInvariant().Replace(" ", string.Empty);
        return trimmed switch
        {
            "a-star" or "astar" => "a*",
            "ungraded" => "u",
            _ => trimmed
        };
    }

    public static int Rank(string keyStage, string grade)
    {
        if (!IsValid(keyStage, grade))
        {
            throw new ArgumentException("Grade is not valid for the key stage.", nameof(grade));
        }

        var scale = ForKeyStage(keyStage);
        var index = scale.ToList().FindIndex(g => string.Equals(g, Normalise(grade), StringComparison.Ordinal));
        return scale.Count - 1 - index;
    }
}
