namespace SchoolsNet.Application.Progress;

public sealed record ProgressCellDto(
    Guid PupilId,
    string Subject,
    string? CurrentGrade,
    string? TargetGrade,
    string? Effort,
    string? Status,
    bool NeedsIntervention,
    Guid? RecordId);

public sealed record ProgressPupilRowDto(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string YearGroup,
    string KeyStage,
    IReadOnlyList<ProgressCellDto> Cells,
    bool NeedsIntervention);

public sealed record ProgressBoardDto(
    string AcademicYear,
    string Checkpoint,
    string? YearGroup,
    string? Subject,
    IReadOnlyList<string> Subjects,
    IReadOnlyList<ProgressPupilRowDto> Rows,
    int InterventionPupilCount);

public sealed record ProgressRecordDto(
    Guid Id,
    Guid PupilId,
    string Subject,
    string AcademicYear,
    string Checkpoint,
    string KeyStage,
    string YearGroup,
    string CurrentGrade,
    string TargetGrade,
    string Effort,
    string Status,
    bool NeedsIntervention);
