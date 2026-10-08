namespace SchoolsNet.Domain.Reporting;

public static class ReportExportFormats
{
    public const string Json = "json";
    public const string Csv = "csv";
    public const string Pdf = "pdf";

    public static readonly IReadOnlyList<string> All = [Json, Csv, Pdf];

    public static bool IsValid(string format) =>
        All.Contains(Normalise(format), StringComparer.OrdinalIgnoreCase);

    public static string Normalise(string format)
    {
        if (string.IsNullOrWhiteSpace(format))
        {
            throw new ArgumentException("Export format is required.", nameof(format));
        }

        return format.Trim().ToLowerInvariant();
    }

    public static string ContentType(string format) => Normalise(format) switch
    {
        Csv => "text/csv; charset=utf-8",
        Pdf => "application/pdf",
        _ => "application/json"
    };

    public static string FileExtension(string format) => Normalise(format) switch
    {
        Csv => "csv",
        Pdf => "pdf",
        _ => "json"
    };
}
