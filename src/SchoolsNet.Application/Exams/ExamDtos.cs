namespace SchoolsNet.Application.Exams;

public sealed record ExamEntryDto(
    Guid Id,
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? YearGroup,
    string Qualification,
    string Subject,
    string Series,
    string EntryCode,
    string KeyStage,
    string Status,
    string? ResultGrade);
