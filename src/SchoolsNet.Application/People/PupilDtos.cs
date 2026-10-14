namespace SchoolsNet.Application.People;

public sealed record PupilDto(
    Guid Id,
    string GivenName,
    string FamilyName,
    string? PreferredName,
    DateOnly? DateOfBirth,
    string? Upn,
    Guid? YearId,
    string? YearGroup,
    string? RegistrationGroup,
    string Status,
    string? SendFlags = null,
    string? SafeguardingNotes = null);

public sealed record ContactDto(
    Guid Id,
    string GivenName,
    string FamilyName,
    string? PreferredName,
    string? Email,
    string? Phone);

public sealed record PupilContactLinkDto(
    Guid Id,
    Guid PupilId,
    Guid ContactId,
    string Relationship,
    int Priority,
    bool HasParentalResponsibility);

public sealed record PupilContactViewDto(
    Guid LinkId,
    Guid ContactId,
    string GivenName,
    string FamilyName,
    string? PreferredName,
    string? Email,
    string? Phone,
    string Relationship,
    int Priority,
    bool HasParentalResponsibility);

public sealed record StaffDto(
    Guid Id,
    string GivenName,
    string FamilyName,
    string? PreferredName,
    string? Email,
    string? StaffCode,
    DateOnly? StartDate,
    string EmploymentStatus,
    Guid? UserAccountId);
