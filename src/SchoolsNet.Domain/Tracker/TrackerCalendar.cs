namespace SchoolsNet.Domain.Tracker;

/// <summary>UK academic year (September–August) and term for PASS Tracker.</summary>
public static class TrackerCalendar
{
    public static string AcademicYearFor(DateOnly date)
    {
        var startYear = date.Month >= 9 ? date.Year : date.Year - 1;
        return $"{startYear}/{startYear + 1}";
    }

    public static string TermFor(DateOnly date) =>
        date.Month switch
        {
            >= 9 and <= 12 => TrackerTerms.Autumn,
            >= 1 and <= 4 => TrackerTerms.Spring,
            _ => TrackerTerms.Summer
        };

    public static string CurrentAcademicYear(DateTimeOffset utcNow) =>
        AcademicYearFor(DateOnly.FromDateTime(utcNow.UtcDateTime));

    public static string CurrentTerm(DateTimeOffset utcNow) =>
        TermFor(DateOnly.FromDateTime(utcNow.UtcDateTime));
}
