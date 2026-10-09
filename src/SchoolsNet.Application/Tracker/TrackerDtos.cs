namespace SchoolsNet.Application.Tracker;

public sealed record TrackerClassSummaryDto(Guid Id, string Name, string Code, string? YearGroup, int MemberCount);

public sealed record TrackerCellDto(
    Guid PupilId,
    string Subject,
    string? Outcome,
    string? Source,
    bool IsGap,
    bool FromStatutoryFeed,
    Guid? JudgementId);

public sealed record TrackerPupilRowDto(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? YearGroup,
    string KeyStage,
    IReadOnlyList<TrackerCellDto> Cells,
    bool HasGap);

public sealed record TrackerGridDto(
    Guid? TeachingGroupId,
    string TeachingGroupName,
    string AcademicYear,
    string Term,
    IReadOnlyList<string> Subjects,
    IReadOnlyList<TrackerPupilRowDto> Rows,
    int GapPupilCount);

public sealed record TrackerGapDto(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? YearGroup,
    string KeyStage,
    IReadOnlyList<string> GapSubjects);

public sealed record TrackerIngestResultDto(int Inserted, int Updated, int SkippedFormative);

public sealed record TrackerJudgementDto(
    Guid Id,
    Guid PupilId,
    string Subject,
    string AcademicYear,
    string Term,
    string Outcome,
    string Source,
    bool IsGap);
