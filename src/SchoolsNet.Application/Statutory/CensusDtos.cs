namespace SchoolsNet.Application.Statutory;

public sealed record CensusReturnSummaryDto(
    Guid Id,
    string ReturnType,
    string AcademicYear,
    DateOnly CensusDate,
    string Status,
    int MemberCount,
    int ErrorCount,
    int WarningCount);

public sealed record CensusMemberDto(
    Guid Id,
    string SourceEntityType,
    Guid SourceEntityId,
    string GivenName,
    string FamilyName,
    IReadOnlyDictionary<string, string?> Fields);

public sealed record CensusIssueDto(
    Guid Id,
    Guid? MemberId,
    string Code,
    string Severity,
    string Message,
    string? FieldName);

public sealed record CensusOverrideDto(
    Guid Id,
    Guid MemberId,
    string FieldName,
    string? PreviousValue,
    string? OverrideValue,
    string Reason,
    DateTimeOffset RecordedAt);

public sealed record CensusReturnDto(
    Guid Id,
    string ReturnType,
    string AcademicYear,
    DateOnly CensusDate,
    string Status,
    IReadOnlyList<CensusMemberDto> Members,
    IReadOnlyList<CensusIssueDto> Issues,
    IReadOnlyList<CensusOverrideDto> Overrides,
    string? SubmissionArtefact);
