namespace SchoolsNet.Application.Assessments;

public sealed record StatutoryAssessmentDto(
    Guid Id,
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string AssessmentType,
    string Subject,
    string AcademicYear,
    string Result,
    DateOnly ResultDate);

public sealed record AssessmentIssueDto(Guid Id, Guid? ResultId, string Code, string Severity, string Message);

public sealed record AssessmentSubmissionDto(
    Guid Id,
    string AssessmentType,
    string AcademicYear,
    string Status,
    IReadOnlyList<Guid> ResultIds,
    IReadOnlyList<AssessmentIssueDto> Issues,
    string? SubmissionArtefact);

public sealed record AssessmentSubmissionSummaryDto(
    Guid Id,
    string AssessmentType,
    string AcademicYear,
    string Status,
    int ResultCount);
