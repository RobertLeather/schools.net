namespace SchoolsNet.Domain.Progress;

/// <summary>SECND-01 / SECND-02: current grade compared with the target grade.</summary>
public static class ProgressStatuses
{
    public const string Ahead = "ahead";
    public const string OnTrack = "on_track";
    public const string Below = "below";
    public const string WellBelow = "well_below";

    public static string Compare(string keyStage, string currentGrade, string targetGrade)
    {
        var delta = ProgressGrades.Rank(keyStage, currentGrade) - ProgressGrades.Rank(keyStage, targetGrade);
        return delta switch
        {
            > 0 => Ahead,
            0 => OnTrack,
            -1 => Below,
            _ => WellBelow
        };
    }

    public static bool IsOnTrackOrAbove(string status) =>
        status is Ahead or OnTrack;

    public static bool NeedsIntervention(string status) =>
        status is Below or WellBelow;
}
