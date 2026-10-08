namespace SchoolsNet.Website.Services;

/// <summary>Localisation keys for Phase 3 report catalog titles (RPT-01, RPT-02).</summary>
public static class ReportUi
{
    public static string TitleKey(string reportId) => reportId switch
    {
        "attendance" => "ReportAttendance",
        "behaviour" => "ReportBehaviour",
        "meals" => "ReportMeals",
        "census-readiness" => "ReportCensusReadiness",
        "slt-summary" => "ReportSltSummary",
        "mat-summary" => "ReportMatSummary",
        _ => "ReportsTitle"
    };

    public static string CategoryKey(string category) =>
        string.Equals(category, "decision", StringComparison.OrdinalIgnoreCase)
            ? "DecisionReports"
            : "OperationalReports";
}
