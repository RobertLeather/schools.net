namespace SchoolsNet.Domain.Tracker;

/// <summary>PT-01: EYFS–KS2 year groups and subjects for PASS Tracker.</summary>
public static class TrackerFramework
{
    public static string? KeyStageForYearGroup(string? yearGroup)
    {
        var token = NormaliseYearGroup(yearGroup);
        if (token is null)
        {
            return null;
        }

        return token switch
        {
            "n" or "n1" or "n2" or "r" or "reception" or "eyfs" => TrackerKeyStages.Eyfs,
            "1" or "y1" => TrackerKeyStages.KeyStage1,
            "2" or "y2" => TrackerKeyStages.KeyStage1,
            "3" or "y3" => TrackerKeyStages.KeyStage2,
            "4" or "y4" => TrackerKeyStages.KeyStage2,
            "5" or "y5" => TrackerKeyStages.KeyStage2,
            "6" or "y6" => TrackerKeyStages.KeyStage2,
            _ => null
        };
    }

    public static bool IsPrimaryYearGroup(string? yearGroup) =>
        KeyStageForYearGroup(yearGroup) is not null;

    public static IReadOnlyList<string> SubjectsForKeyStage(string keyStage)
    {
        var normalised = TrackerKeyStages.Normalise(keyStage);
        return normalised == TrackerKeyStages.KeyStage1
            ? TrackerSubjects.All
            : TrackerSubjects.Core;
    }

    public static IReadOnlyList<string> SubjectsForYearGroup(string? yearGroup)
    {
        var keyStage = KeyStageForYearGroup(yearGroup);
        return keyStage is null ? [] : SubjectsForKeyStage(keyStage);
    }

    public static string DisplayYearGroup(string? yearGroup)
    {
        var token = NormaliseYearGroup(yearGroup);
        return token switch
        {
            "n" or "n1" or "n2" => "N",
            "r" or "reception" or "eyfs" => "R",
            "1" or "y1" => "Y1",
            "2" or "y2" => "Y2",
            "3" or "y3" => "Y3",
            "4" or "y4" => "Y4",
            "5" or "y5" => "Y5",
            "6" or "y6" => "Y6",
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
