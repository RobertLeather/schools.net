namespace SchoolsNet.Application.Tracker;

public sealed record RoleHomeLinkDto(string Href, string Key);

public sealed record RoleHomeMetricDto(string Key, string Value);

public sealed record RoleHomeAlertDto(string Key, string Detail);

public sealed record MatSchoolHomeDto(
    string Slug,
    string Name,
    int PupilCount,
    decimal AttendanceRate,
    int OpenIncidents,
    int GapPupilCount);

public sealed record RoleHomeDto(
    string RoleView,
    IReadOnlyList<RoleHomeLinkDto> Links,
    IReadOnlyList<RoleHomeMetricDto> Metrics,
    IReadOnlyList<RoleHomeAlertDto> Alerts,
    IReadOnlyList<MatSchoolHomeDto> TrustSchools);
