namespace SchoolsNet.Application.Reporting;

public sealed record ReportDefinitionDto(
    string Id,
    string Title,
    string Category,
    bool IsMatAggregate,
    bool MayIncludeSensitiveFields);

public sealed record ReportColumnDto(string Key, string Header, bool Sensitive);

public sealed record ReportTableDto(
    string Title,
    IReadOnlyList<ReportColumnDto> Columns,
    IReadOnlyList<IReadOnlyList<string>> Rows,
    IReadOnlyDictionary<string, string> Summary);

public sealed record ReportResultDto(
    string ReportId,
    string Title,
    string Category,
    DateOnly From,
    DateOnly To,
    bool IncludedSensitiveFields,
    IReadOnlyList<ReportTableDto> Tables);

public sealed record ReportRunSummaryDto(
    Guid Id,
    string ReportId,
    string Category,
    DateOnly From,
    DateOnly To,
    string Format,
    int RowCount,
    bool IncludedSensitiveFields,
    DateTimeOffset RunAt);

public sealed record ReportFileDto(
    string FileName,
    string ContentType,
    byte[] Content);
