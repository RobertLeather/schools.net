namespace SchoolsNet.Website.Services;

/// <summary>SECND-01 / SECND-02 / ESS-01: localisation keys for secondary screens.</summary>
public static class SecondaryUi
{
    public static string SubjectKey(string subject) => subject.ToLowerInvariant() switch
    {
        "english" => "SubjectEnglish",
        "maths" => "SubjectMaths",
        "science" => "SubjectScience",
        "history" => "SubjectHistory",
        "geography" => "SubjectGeography",
        "computing" => "SubjectComputing",
        "languages" => "SubjectLanguages",
        _ => "Subject"
    };

    public static string CheckpointKey(string checkpoint) => TrackerUi.TermKey(checkpoint);

    public static string StatusKey(string? status) => status?.ToLowerInvariant() switch
    {
        "ahead" => "StatusAhead",
        "on_track" => "StatusOnTrack",
        "below" => "StatusBelow",
        "well_below" => "StatusWellBelow",
        _ => "ProgressStatus"
    };

    public static string EffortKey(string? effort) => effort?.ToLowerInvariant() switch
    {
        "excellent" => "EffortExcellent",
        "good" => "EffortGood",
        "requires_improvement" => "EffortRequiresImprovement",
        _ => "Effort"
    };

    public static string KeyStageKey(string? keyStage) => keyStage?.ToLowerInvariant() switch
    {
        "ks3" => "KeyStage3",
        "ks4" => "KeyStage4",
        "ks5" => "KeyStage5",
        "all" => "KeyStageAll",
        _ => "KeyStage"
    };

    public static string QualificationKey(string qualification) => qualification.ToLowerInvariant() switch
    {
        "gcse" => "QualificationGcse",
        "a_level" => "QualificationALevel",
        _ => "ExamQualification"
    };

    public static string ExamStatusKey(string status) => status.ToLowerInvariant() switch
    {
        "entered" => "ExamEntered",
        "withdrawn" => "ExamWithdrawn",
        "resulted" => "ExamResulted",
        _ => "ExamStatus"
    };

    public static string JudgementKey(string judgement) => judgement.ToLowerInvariant() switch
    {
        "strength" => "SefStrength",
        "area_for_development" => "SefAreaForDevelopment",
        _ => "SefJudgement"
    };

    public static string FormatGrade(string? grade) => grade switch
    {
        null or "" => "—",
        "a*" => "A*",
        "u" => "U",
        _ when grade.Length == 1 && char.IsLetter(grade[0]) => grade.ToUpperInvariant(),
        _ => grade
    };

    public static IReadOnlyList<string> GradesFor(string keyStage) =>
        string.Equals(keyStage, "ks5", StringComparison.OrdinalIgnoreCase)
            ? ["a*", "a", "b", "c", "d", "e", "u"]
            : ["9", "8", "7", "6", "5", "4", "3", "2", "1", "u"];
}
