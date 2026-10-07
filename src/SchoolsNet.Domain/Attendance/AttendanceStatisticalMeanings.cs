namespace SchoolsNet.Domain.Attendance;

public static class AttendanceStatisticalMeanings
{
    public const string Present = "present";
    public const string AuthorisedAbsence = "authorised_absence";
    public const string UnauthorisedAbsence = "unauthorised_absence";
    public const string ApprovedEducationalActivity = "approved_educational_activity";
    public const string NotRequired = "not_required";

    public static readonly IReadOnlyList<string> All =
    [
        Present,
        AuthorisedAbsence,
        UnauthorisedAbsence,
        ApprovedEducationalActivity,
        NotRequired
    ];

    public static bool IsValid(string meaning) =>
        All.Contains(meaning, StringComparer.OrdinalIgnoreCase);

    public static bool CountsAsPresent(string meaning) =>
        string.Equals(meaning, Present, StringComparison.OrdinalIgnoreCase)
        || string.Equals(meaning, ApprovedEducationalActivity, StringComparison.OrdinalIgnoreCase);

    public static bool CountsAsPossible(string meaning) =>
        !string.Equals(meaning, NotRequired, StringComparison.OrdinalIgnoreCase);
}
