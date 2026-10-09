namespace SchoolsNet.Website.Services;

public static class TrackerUi
{
    public static string SubjectKey(string subject) => subject.ToLowerInvariant() switch
    {
        "reading" => "SubjectReading",
        "writing" => "SubjectWriting",
        "maths" => "SubjectMaths",
        "phonics" => "SubjectPhonics",
        _ => "Subject"
    };

    public static string OutcomeKey(string? outcome) => outcome?.ToLowerInvariant() switch
    {
        "below" => "OutcomeBelow",
        "working_towards" => "OutcomeWorkingTowards",
        "expected" => "OutcomeExpected",
        "greater_depth" => "OutcomeGreaterDepth",
        _ => "Outcome"
    };

    public static string TermKey(string term) => term.ToLowerInvariant() switch
    {
        "autumn" => "TermAutumn",
        "spring" => "TermSpring",
        "summer" => "TermSummer",
        _ => "Term"
    };

    public static string RoleViewKey(string roleView) => roleView.ToLowerInvariant() switch
    {
        "teacher" => "RoleViewTeacher",
        "sbm" => "RoleViewSbm",
        "slt" => "RoleViewSlt",
        "mat" => "RoleViewMat",
        _ => "RoleViewStaff"
    };
}
