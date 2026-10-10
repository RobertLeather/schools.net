namespace SchoolsNet.Domain.Progress;

/// <summary>SECND-02: KS3–KS5 year groups for Pupil Progress and PASS Analytics.</summary>
public static class SecondaryFramework
{
    public static readonly IReadOnlyList<string> YearGroups = ["Y7", "Y8", "Y9", "Y10", "Y11", "Y12", "Y13"];

    public static string? KeyStageForYearGroup(string? yearGroup)
    {
        var token = NormaliseYearGroup(yearGroup);
        return token switch
        {
            "7" or "y7" => SecondaryKeyStages.KeyStage3,
            "8" or "y8" => SecondaryKeyStages.KeyStage3,
            "9" or "y9" => SecondaryKeyStages.KeyStage3,
            "10" or "y10" => SecondaryKeyStages.KeyStage4,
            "11" or "y11" => SecondaryKeyStages.KeyStage4,
            "12" or "y12" => SecondaryKeyStages.KeyStage5,
            "13" or "y13" => SecondaryKeyStages.KeyStage5,
            _ => null
        };
    }

    public static bool IsSecondaryYearGroup(string? yearGroup) =>
        KeyStageForYearGroup(yearGroup) is not null;

    public static string DisplayYearGroup(string? yearGroup)
    {
        var token = NormaliseYearGroup(yearGroup);
        return token switch
        {
            "7" or "y7" => "Y7",
            "8" or "y8" => "Y8",
            "9" or "y9" => "Y9",
            "10" or "y10" => "Y10",
            "11" or "y11" => "Y11",
            "12" or "y12" => "Y12",
            "13" or "y13" => "Y13",
            _ => yearGroup?.Trim() ?? "—"
        };
    }

    public static string? NormaliseYearGroup(string? yearGroup)
    {
        if (string.IsNullOrWhiteSpace(yearGroup))
        {
            return null;
        }

        var trimmed = yearGroup.Trim().ToLowerInvariant().Replace(" ", string.Empty);
        if (trimmed.StartsWith("year", StringComparison.Ordinal))
        {
            trimmed = trimmed[4..];
        }

        return trimmed;
    }
}
