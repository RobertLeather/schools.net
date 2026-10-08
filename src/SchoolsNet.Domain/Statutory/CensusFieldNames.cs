namespace SchoolsNet.Domain.Statutory;

public static class CensusFieldNames
{
    public const string GivenName = "given_name";
    public const string FamilyName = "family_name";
    public const string Upn = "upn";
    public const string DateOfBirth = "date_of_birth";
    public const string YearGroup = "year_group";
    public const string RegistrationGroup = "registration_group";
    public const string Status = "status";
    public const string FsmEligibility = "fsm_eligibility";
    public const string SessionsPossible = "sessions_possible";
    public const string SessionsAttended = "sessions_attended";
    public const string SendProvision = "send_provision";
    public const string StaffCode = "staff_code";
    public const string StartDate = "start_date";
    public const string EmploymentStatus = "employment_status";
    public const string Email = "email";

    public static readonly IReadOnlyList<string> PupilFields =
    [
        GivenName, FamilyName, Upn, DateOfBirth, YearGroup, RegistrationGroup, Status,
        FsmEligibility, SessionsPossible, SessionsAttended, SendProvision
    ];

    public static readonly IReadOnlyList<string> StaffFields =
    [
        GivenName, FamilyName, StaffCode, StartDate, EmploymentStatus, Email
    ];

    public static bool IsKnown(string fieldName) =>
        PupilFields.Contains(fieldName, StringComparer.OrdinalIgnoreCase)
        || StaffFields.Contains(fieldName, StringComparer.OrdinalIgnoreCase);

    public static string Normalise(string fieldName)
    {
        if (string.IsNullOrWhiteSpace(fieldName))
        {
            throw new ArgumentException("Field name is required.", nameof(fieldName));
        }

        var normalised = fieldName.Trim().ToLowerInvariant();
        if (!IsKnown(normalised))
        {
            throw new ArgumentException("Unknown census field.", nameof(fieldName));
        }

        return normalised;
    }
}
