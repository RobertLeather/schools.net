using SchoolsNet.Domain.Statutory;

namespace SchoolsNet.Domain.Reporting;

/// <summary>RPT-01: census/SWF readiness from live return workspaces (STAT-01–04).</summary>
public static class CensusReadinessReportBuilder
{
    public static ReportResult Build(ReportPeriod period, IReadOnlyList<CensusReturn> returns)
    {
        ArgumentNullException.ThrowIfNull(returns);

        var rows = returns
            .OrderByDescending(r => r.CensusDate)
            .ThenBy(r => r.ReturnType)
            .Select(r =>
            {
                var errors = r.Issues.Count(i =>
                    string.Equals(i.Severity, CensusSeverities.Error, StringComparison.OrdinalIgnoreCase));
                var warnings = r.Issues.Count(i =>
                    string.Equals(i.Severity, CensusSeverities.Warning, StringComparison.OrdinalIgnoreCase));
                var ready = errors == 0
                    && (r.Status is CensusReturnStatuses.Validated or CensusReturnStatuses.Submitted);
                return (IReadOnlyList<string>)
                [
                    r.ReturnType,
                    r.AcademicYear,
                    r.CensusDate.ToString("yyyy-MM-dd"),
                    r.Status,
                    r.Members.Count.ToString(),
                    errors.ToString(),
                    warnings.ToString(),
                    ready ? "ready" : "not_ready"
                ];
            })
            .ToList();

        var outstanding = returns.Count(r => r.Status != CensusReturnStatuses.Submitted);
        var table = new ReportTable(
            "Returns",
            [
                new ReportColumn("returnType", "Return type"),
                new ReportColumn("academicYear", "Academic year"),
                new ReportColumn("censusDate", "Census date"),
                new ReportColumn("status", "Status"),
                new ReportColumn("members", "Members"),
                new ReportColumn("errors", "Errors"),
                new ReportColumn("warnings", "Warnings"),
                new ReportColumn("readiness", "Readiness")
            ],
            rows,
            new Dictionary<string, string>
            {
                ["outstanding"] = outstanding.ToString(),
                ["total"] = returns.Count.ToString()
            });

        return new ReportResult(
            ReportIds.CensusReadiness,
            "Census readiness",
            ReportCategories.Operational,
            period.From,
            period.To,
            includedSensitiveFields: false,
            [table]);
    }
}
