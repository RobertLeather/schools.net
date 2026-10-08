namespace SchoolsNet.Domain.Statutory;

/// <summary>STAT-05: live MIS snapshot used to collect a census without re-keying.</summary>
public sealed record CensusPupilSnapshot(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? Upn,
    DateOnly? DateOfBirth,
    string? YearGroup,
    string? RegistrationGroup,
    string Status,
    string? FsmEligibility,
    int SessionsPossible,
    int SessionsAttended,
    string? SendProvision);

public sealed record CensusStaffSnapshot(
    Guid StaffId,
    string GivenName,
    string FamilyName,
    string? StaffCode,
    DateOnly? StartDate,
    string EmploymentStatus,
    string? Email);
