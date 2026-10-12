namespace SchoolsNet.Application.Observe;

public sealed record ImprovementPriorityDto(
    Guid Id,
    string Title,
    string Description,
    string AcademicYear,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record LessonObservationDto(
    Guid Id,
    Guid TeacherStaffId,
    string TeacherGivenName,
    string TeacherFamilyName,
    Guid ImprovementPriorityId,
    string PriorityTitle,
    DateTimeOffset ObservedAt,
    string Subject,
    string YearGroup,
    string Judgement,
    string Notes);

public sealed record OpenImprovementPriorityCommand(string Title, string Description, string AcademicYear);

public sealed record RecordLessonObservationCommand(
    Guid TeacherStaffId,
    Guid ImprovementPriorityId,
    DateTimeOffset ObservedAt,
    string Subject,
    string YearGroup,
    string Judgement,
    string Notes);
