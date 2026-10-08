namespace SchoolsNet.Application.Transfers;

public sealed record CtfExportDto(
    Guid Id,
    string FileName,
    string Xml,
    int PupilCount,
    DateTimeOffset GeneratedAt);

public sealed record CtfExportSummaryDto(
    Guid Id,
    string FileName,
    int PupilCount,
    DateTimeOffset GeneratedAt);

public sealed record CtfConflictDto(
    Guid Id,
    Guid? ExistingPupilId,
    string? IncomingUpn,
    string IncomingGivenName,
    string IncomingFamilyName,
    string? IncomingDateOfBirth,
    string Reason,
    string Resolution);

public sealed record CtfImportDto(
    Guid Id,
    string FileName,
    string Status,
    int CreatedCount,
    int UpdatedCount,
    int SkippedCount,
    DateTimeOffset ImportedAt,
    IReadOnlyList<CtfConflictDto> Conflicts);

public sealed record S2STransferDto(
    Guid Id,
    Guid CtfExportId,
    string Endpoint,
    string Status,
    int? HttpStatusCode,
    string Summary,
    DateTimeOffset SentAt);
