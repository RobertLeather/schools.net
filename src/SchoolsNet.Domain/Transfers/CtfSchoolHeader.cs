namespace SchoolsNet.Domain.Transfers;

public sealed record CtfSchoolHeader(
    string SchoolName,
    string? Urn,
    string? LaEstab,
    string AcademicYear);
