namespace SchoolsNet.Application.Analytics;

public sealed record SubjectPerformanceDto(
    string KeyStage,
    string Subject,
    int Assessed,
    int OnTrackOrAbove,
    int Below,
    int WellBelow,
    decimal? ProgressRate);

public sealed record KeyStagePerformanceDto(
    string KeyStage,
    int PupilCount,
    IReadOnlyList<SubjectPerformanceDto> Subjects);

public sealed record InterventionCandidateDto(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string YearGroup,
    string KeyStage,
    string Subject,
    string CurrentGrade,
    string TargetGrade,
    string Status);

public sealed record SefGeneratedLineDto(
    string KeyStage,
    string Subject,
    string Judgement,
    int OnTrackOrAbove,
    int Assessed);

public sealed record AnalyticsSnapshotDto(
    string AcademicYear,
    string Checkpoint,
    IReadOnlyList<KeyStagePerformanceDto> KeyStages,
    int OnTrackOrAbove,
    int Assessed,
    decimal? ProgressRate,
    IReadOnlyList<InterventionCandidateDto> Candidates,
    IReadOnlyList<SefGeneratedLineDto> SefLines);

public sealed record InterventionDto(
    Guid Id,
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string Subject,
    string AcademicYear,
    string KeyStage,
    string Reason,
    string Action,
    string Status,
    DateTimeOffset OpenedAt,
    DateTimeOffset? ClosedAt);

public sealed record SefEvidenceDto(
    Guid Id,
    string AcademicYear,
    string KeyStage,
    string Aspect,
    string Judgement,
    string Statement,
    DateTimeOffset RecordedAt);
