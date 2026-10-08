namespace SchoolsNet.Domain.Reporting;

/// <summary>Stable report identifiers (RPT-01, RPT-02).</summary>
public static class ReportIds
{
    public const string Attendance = "attendance";
    public const string Behaviour = "behaviour";
    public const string Meals = "meals";
    public const string CensusReadiness = "census-readiness";
    public const string SltSummary = "slt-summary";
    public const string MatSummary = "mat-summary";

    public static readonly IReadOnlyList<string> All =
    [
        Attendance,
        Behaviour,
        Meals,
        CensusReadiness,
        SltSummary,
        MatSummary
    ];

    public static bool IsValid(string reportId) =>
        All.Contains(Normalise(reportId), StringComparer.OrdinalIgnoreCase);

    public static string Normalise(string reportId)
    {
        if (string.IsNullOrWhiteSpace(reportId))
        {
            throw new ArgumentException("Report id is required.", nameof(reportId));
        }

        return reportId.Trim().ToLowerInvariant();
    }
}
