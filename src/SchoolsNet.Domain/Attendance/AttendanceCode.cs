using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Attendance;

public sealed class AttendanceCode : Entity
{
    public string Code { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public string StatisticalMeaning { get; private set; } = null!;

    private AttendanceCode()
    {
    }

    private AttendanceCode(Guid id, string code, string description, string statisticalMeaning) : base(id)
    {
        Code = code;
        Description = description;
        StatisticalMeaning = statisticalMeaning;
    }

    public static AttendanceCode Create(string code, string description, string statisticalMeaning)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Code is required.", nameof(code));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Description is required.", nameof(description));
        }

        if (string.IsNullOrWhiteSpace(statisticalMeaning)
            || !AttendanceStatisticalMeanings.IsValid(statisticalMeaning.Trim()))
        {
            throw new ArgumentException("Statistical meaning is not recognised.", nameof(statisticalMeaning));
        }

        return new AttendanceCode(
            Guid.CreateVersion7(),
            code.Trim(),
            description.Trim(),
            statisticalMeaning.Trim().ToLowerInvariant());
    }

    public bool CountsAsPresent => AttendanceStatisticalMeanings.CountsAsPresent(StatisticalMeaning);

    public bool CountsAsPossible => AttendanceStatisticalMeanings.CountsAsPossible(StatisticalMeaning);

    /// <summary>ATT-01: working set of DfE-style session codes for daily registers.</summary>
    public static IReadOnlyList<AttendanceCode> SeedStatutory() =>
    [
        Create("/", "Present", AttendanceStatisticalMeanings.Present),
        Create("L", "Late (before registers closed)", AttendanceStatisticalMeanings.Present),
        Create("B", "Educated off site", AttendanceStatisticalMeanings.ApprovedEducationalActivity),
        Create("V", "Educational visit or trip", AttendanceStatisticalMeanings.ApprovedEducationalActivity),
        Create("P", "Approved sporting activity", AttendanceStatisticalMeanings.ApprovedEducationalActivity),
        Create("I", "Illness", AttendanceStatisticalMeanings.AuthorisedAbsence),
        Create("M", "Medical or dental appointment", AttendanceStatisticalMeanings.AuthorisedAbsence),
        Create("C", "Other authorised circumstances", AttendanceStatisticalMeanings.AuthorisedAbsence),
        Create("H", "Family holiday (authorised)", AttendanceStatisticalMeanings.AuthorisedAbsence),
        Create("E", "Excluded", AttendanceStatisticalMeanings.AuthorisedAbsence),
        Create("N", "No reason yet provided", AttendanceStatisticalMeanings.UnauthorisedAbsence),
        Create("O", "Unauthorised absence", AttendanceStatisticalMeanings.UnauthorisedAbsence),
        Create("G", "Family holiday (unauthorised)", AttendanceStatisticalMeanings.UnauthorisedAbsence),
        Create("U", "Late (after registers closed)", AttendanceStatisticalMeanings.UnauthorisedAbsence),
        Create("#", "School closed to pupils", AttendanceStatisticalMeanings.NotRequired)
    ];
}
