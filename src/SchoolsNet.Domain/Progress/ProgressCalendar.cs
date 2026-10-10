namespace SchoolsNet.Domain.Progress;

/// <summary>UK academic year (September–August) and checkpoint for Pupil Progress.</summary>
public static class ProgressCalendar
{
    public static string AcademicYearFor(DateOnly date)
    {
        var startYear = date.Month >= 9 ? date.Year : date.Year - 1;
        return $"{startYear}/{startYear + 1}";
    }

    public static string CheckpointFor(DateOnly date) =>
        date.Month switch
        {
            >= 9 and <= 12 => ProgressCheckpoints.Autumn,
            >= 1 and <= 4 => ProgressCheckpoints.Spring,
            _ => ProgressCheckpoints.Summer
        };

    public static string CurrentAcademicYear(DateTimeOffset utcNow) =>
        AcademicYearFor(DateOnly.FromDateTime(utcNow.UtcDateTime));

    public static string CurrentCheckpoint(DateTimeOffset utcNow) =>
        CheckpointFor(DateOnly.FromDateTime(utcNow.UtcDateTime));
}
