namespace SchoolsNet.Application.Attendance;

public sealed record AttendanceCodeDto(string Code, string Description, string StatisticalMeaning);

public sealed record AttendanceMarkDto(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string Code,
    string? Notes,
    DateTimeOffset MarkedAt,
    DateTimeOffset? LastAmendedAt);

public sealed record AttendanceRegisterDto(
    Guid Id,
    Guid TeachingGroupId,
    string TeachingGroupName,
    DateOnly SessionDate,
    string Session,
    string Status,
    Guid TakenByUserId,
    DateTimeOffset? TakenAt,
    IReadOnlyList<AttendanceMarkDto> Marks);

public sealed record AttendanceRegisterSummaryDto(
    Guid Id,
    Guid TeachingGroupId,
    string TeachingGroupName,
    DateOnly SessionDate,
    string Session,
    string Status,
    int MarkCount);

public sealed record PupilAttendanceRateDto(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? YearGroup,
    string? RegistrationGroup,
    int PresentSessions,
    int PossibleSessions,
    decimal Rate);

public sealed record GroupAttendanceRateDto(
    Guid TeachingGroupId,
    string Name,
    string? YearGroup,
    int PresentSessions,
    int PossibleSessions,
    decimal Rate);

public sealed record YearAttendanceRateDto(
    string YearGroup,
    int PresentSessions,
    int PossibleSessions,
    decimal Rate);

public sealed record AttendanceTrendsDto(
    DateOnly From,
    DateOnly To,
    IReadOnlyList<PupilAttendanceRateDto> Pupils,
    IReadOnlyList<GroupAttendanceRateDto> Groups,
    IReadOnlyList<YearAttendanceRateDto> Years);

public sealed record AttendanceInterventionDto(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? YearGroup,
    string Flag,
    decimal Rate,
    decimal? ComparisonRate);

public sealed record PupilAttendanceFeedDto(
    Guid PupilId,
    int PresentSessions,
    int PossibleSessions,
    decimal Rate,
    IReadOnlyList<PupilAttendanceMarkViewDto> RecentMarks);

public sealed record PupilAttendanceMarkViewDto(
    DateOnly SessionDate,
    string Session,
    string Code,
    string? Notes,
    string TeachingGroupName);
