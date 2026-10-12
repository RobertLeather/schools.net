namespace SchoolsNet.Application.Mat;

public sealed record MatDashboardSchoolDto(
    string Slug,
    string Name,
    int PupilCount,
    decimal AttendanceRate,
    int PersistentAbsenceCount,
    int OpenBehaviourIncidents,
    int FsmEligibleCount,
    int TrackerPupilCount,
    int GapPupilCount);

public sealed record MatDashboardDto(
    DateOnly From,
    DateOnly To,
    int SchoolCount,
    int PupilCount,
    decimal AttendanceRate,
    int PersistentAbsenceCount,
    int OpenBehaviourIncidents,
    int GapPupilCount,
    IReadOnlyList<MatDashboardSchoolDto> Schools);
