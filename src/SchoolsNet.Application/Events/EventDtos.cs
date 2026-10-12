namespace SchoolsNet.Application.Events;

public sealed record EventAssignmentDto(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? YearGroup,
    string ConsentStatus,
    string AttendanceStatus);

public sealed record SchoolEventDto(
    Guid Id,
    string Title,
    string EventType,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Location,
    string Status,
    int AssignedCount,
    int ConsentedCount,
    int PresentCount,
    IReadOnlyList<EventAssignmentDto> Assignments);

public sealed record CreateSchoolEventCommand(
    string Title,
    string EventType,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Location);

public sealed record AssignEventPupilsCommand(Guid EventId, IReadOnlyList<Guid> PupilIds);

public sealed record RecordEventConsentCommand(Guid EventId, Guid PupilId, string ConsentStatus);

public sealed record RecordEventAttendanceCommand(Guid EventId, Guid PupilId, string AttendanceStatus);

public sealed record CancelSchoolEventCommand(Guid EventId);
