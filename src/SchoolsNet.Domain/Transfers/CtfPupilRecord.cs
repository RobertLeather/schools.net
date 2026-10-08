namespace SchoolsNet.Domain.Transfers;

public sealed record CtfPupilRecord(
    string? Upn,
    string GivenName,
    string FamilyName,
    DateOnly? DateOfBirth,
    string? YearGroup,
    string? RegistrationGroup,
    string? Status,
    string? FsmEligibility,
    string? SendProvision);
