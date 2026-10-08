namespace SchoolsNet.Domain.Reporting;

/// <summary>
/// Authorised MAT aggregate for one school (RPT-02, RPT-04). Contains no pupil names
/// or safeguarding note bodies — counts and rates only.
/// </summary>
public sealed record SchoolAggregateSnapshot(
    Guid TenantId,
    string Slug,
    string Name,
    int PupilCount,
    decimal AttendanceRate,
    int PersistentAbsenceCount,
    int OpenBehaviourIncidents,
    int FsmEligibleCount,
    int CensusOutstandingCount);

public static class SchoolAggregateCalculator
{
    public static SchoolAggregateSnapshot Calculate(
        Guid tenantId,
        string slug,
        string name,
        AttendanceCohortSnapshot attendance,
        int pupilCount,
        int openBehaviourIncidents,
        int fsmEligibleCount,
        int censusOutstandingCount)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new ArgumentException("Slug is required.", nameof(slug));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name is required.", nameof(name));
        }

        var persistent = attendance.Pupils.Count(p =>
            Domain.Attendance.AttendanceTrendCalculator.IsPersistentAbsence(
                new Domain.Attendance.AttendanceRate(p.PresentSessions, p.PossibleSessions, p.Rate)));

        return new SchoolAggregateSnapshot(
            tenantId,
            slug,
            name,
            pupilCount,
            attendance.Overall.Rate,
            persistent,
            openBehaviourIncidents,
            fsmEligibleCount,
            censusOutstandingCount);
    }
}

public static class MatSummaryReportBuilder
{
    public static ReportResult Build(ReportPeriod period, IReadOnlyList<SchoolAggregateSnapshot> schools)
    {
        ArgumentNullException.ThrowIfNull(schools);

        var rows = schools
            .OrderBy(s => s.Name)
            .Select(s => (IReadOnlyList<string>)
            [
                s.Name,
                s.Slug,
                s.PupilCount.ToString(),
                AttendanceReportBuilder.FormatRate(s.AttendanceRate),
                s.PersistentAbsenceCount.ToString(),
                s.OpenBehaviourIncidents.ToString(),
                s.FsmEligibleCount.ToString(),
                s.CensusOutstandingCount.ToString()
            ])
            .ToList();

        var table = new ReportTable(
            "Trust schools",
            [
                new ReportColumn("name", "School"),
                new ReportColumn("slug", "Slug"),
                new ReportColumn("pupils", "Pupils"),
                new ReportColumn("attendanceRate", "Attendance rate"),
                new ReportColumn("persistentAbsence", "Persistent absence"),
                new ReportColumn("openIncidents", "Open incidents"),
                new ReportColumn("fsm", "FSM / UIFSM"),
                new ReportColumn("censusOutstanding", "Census outstanding")
            ],
            rows,
            new Dictionary<string, string>
            {
                ["schoolCount"] = schools.Count.ToString()
            });

        return new ReportResult(
            ReportIds.MatSummary,
            "MAT summary",
            ReportCategories.Decision,
            period.From,
            period.To,
            includedSensitiveFields: false,
            [table]);
    }
}
