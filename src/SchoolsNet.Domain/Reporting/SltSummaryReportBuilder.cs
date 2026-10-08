using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Behaviour;
using SchoolsNet.Domain.Meals;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Statutory;

namespace SchoolsNet.Domain.Reporting;

/// <summary>RPT-02: SLT decision summary — trends, cohorts, exceptions. No safeguarding note bodies (SEC-08).</summary>
public static class SltSummaryReportBuilder
{
    public static ReportResult Build(
        ReportPeriod period,
        IReadOnlyList<AttendanceRegister> registers,
        IReadOnlyList<AttendanceRegister> earlierRegisters,
        IReadOnlyList<AttendanceRegister> recentRegisters,
        IReadOnlyDictionary<string, AttendanceCode> codes,
        IReadOnlyList<Pupil> pupils,
        IReadOnlyList<TeachingGroup> groups,
        IReadOnlyList<BehaviourIncident> incidents,
        IReadOnlyDictionary<Guid, PupilMealEligibility> eligibility,
        IReadOnlyList<CensusReturn> censusReturns,
        bool includeSensitiveFields)
    {
        ArgumentNullException.ThrowIfNull(pupils);

        var full = AttendanceCohortCalculator.Calculate(registers, codes, pupils, groups);
        var earlier = AttendanceCohortCalculator.Calculate(earlierRegisters, codes, pupils, groups);
        var recent = AttendanceCohortCalculator.Calculate(recentRegisters, codes, pupils, groups);
        var earlierByPupil = earlier.Pupils.ToDictionary(p => p.PupilId);
        var recentByPupil = recent.Pupils.ToDictionary(p => p.PupilId);
        var pupilMap = pupils.ToDictionary(p => p.Id);

        var persistent = full.Pupils
            .Where(p => AttendanceTrendCalculator.IsPersistentAbsence(
                new AttendanceRate(p.PresentSessions, p.PossibleSessions, p.Rate)))
            .ToList();
        var declining = full.Pupils
            .Where(p =>
                recentByPupil.TryGetValue(p.PupilId, out var rec)
                && earlierByPupil.TryGetValue(p.PupilId, out var ear)
                && AttendanceTrendCalculator.IsDeclining(
                    new AttendanceRate(rec.PresentSessions, rec.PossibleSessions, rec.Rate),
                    new AttendanceRate(ear.PresentSessions, ear.PossibleSessions, ear.Rate)))
            .ToList();

        var openIncidents = incidents.Where(i => i.Status == IncidentStatuses.Open).ToList();
        var asOf = period.To;
        var fsm = eligibility.Values.Count(e =>
            e.IsActiveOn(asOf) && MealEligibilityStatuses.CountsAsFree(e.Status));
        var censusOutstanding = censusReturns.Count(r => r.Status != CensusReturnStatuses.Submitted);

        var kpi = new ReportTable(
            "School summary",
            [
                new ReportColumn("metric", "Metric"),
                new ReportColumn("value", "Value")
            ],
            [
                ["Attendance rate", AttendanceReportBuilder.FormatRate(full.Overall.Rate)],
                ["Persistent absence", persistent.Count.ToString()],
                ["Declining attendance", declining.Count.ToString()],
                ["Open behaviour incidents", openIncidents.Count.ToString()],
                ["FSM / UIFSM eligible", fsm.ToString()],
                ["Census returns outstanding", censusOutstanding.ToString()]
            ]);

        var cohorts = new ReportTable(
            "Cohorts",
            [
                new ReportColumn("yearGroup", "Year group"),
                new ReportColumn("rate", "Attendance rate"),
                new ReportColumn("present", "Sessions present"),
                new ReportColumn("possible", "Sessions possible")
            ],
            full.Years
                .Select(y => (IReadOnlyList<string>)
                [
                    y.YearGroup,
                    AttendanceReportBuilder.FormatRate(y.Rate),
                    y.PresentSessions.ToString(),
                    y.PossibleSessions.ToString()
                ])
                .ToList());

        var exceptionColumns = new List<ReportColumn>
        {
            new("type", "Exception"),
            new("familyName", "Family name"),
            new("givenName", "Given name"),
            new("yearGroup", "Year group"),
            new("detail", "Detail")
        };
        if (includeSensitiveFields)
        {
            exceptionColumns.Add(new ReportColumn("sendFlags", "SEND flags", Sensitive: true));
        }

        var exceptionRows = new List<IReadOnlyList<string>>();
        foreach (var pupil in persistent)
        {
            exceptionRows.Add(ExceptionRow(
                "persistent_absence",
                pupil,
                pupilMap,
                AttendanceReportBuilder.FormatRate(pupil.Rate),
                includeSensitiveFields));
        }

        foreach (var pupil in declining)
        {
            exceptionRows.Add(ExceptionRow(
                "declining_trend",
                pupil,
                pupilMap,
                AttendanceReportBuilder.FormatRate(pupil.Rate),
                includeSensitiveFields));
        }

        foreach (var incident in openIncidents.OrderByDescending(i => i.OccurredAt))
        {
            var names = incident.Involvements
                .Select(v => pupilMap.TryGetValue(v.PupilId, out var pupil)
                    ? $"{pupil.Name.FamilyName}, {pupil.Name.GivenName}"
                    : v.PupilId.ToString());
            var first = incident.Involvements
                .Select(v => pupilMap.GetValueOrDefault(v.PupilId))
                .FirstOrDefault(p => p is not null);
            var cells = new List<string>
            {
                "open_incident",
                first?.Name.FamilyName ?? string.Empty,
                first?.Name.GivenName ?? string.Empty,
                first?.YearGroup ?? "—",
                $"{incident.OccurredAt.UtcDateTime:yyyy-MM-dd} {incident.Category}: {string.Join("; ", names)}"
            };
            if (includeSensitiveFields)
            {
                cells.Add(first?.SendFlags ?? string.Empty);
            }

            exceptionRows.Add(cells);
        }

        var exceptions = new ReportTable("Exceptions", exceptionColumns, exceptionRows);
        var result = new ReportResult(
            ReportIds.SltSummary,
            "SLT summary",
            ReportCategories.Decision,
            period.From,
            period.To,
            includeSensitiveFields,
            [kpi, cohorts, exceptions]);

        if (result.Tables.SelectMany(t => t.Columns).Any(c =>
                string.Equals(c.Key, BehaviourReportBuilder.SafeguardingNotesKey, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("SLT summaries must not include safeguarding note bodies.");
        }

        return result;
    }

    private static IReadOnlyList<string> ExceptionRow(
        string type,
        PupilAttendanceSnapshot pupil,
        IReadOnlyDictionary<Guid, Pupil> pupilMap,
        string detail,
        bool includeSensitiveFields)
    {
        var cells = new List<string>
        {
            type,
            pupil.FamilyName,
            pupil.GivenName,
            pupil.YearGroup ?? "—",
            detail
        };
        if (includeSensitiveFields)
        {
            pupilMap.TryGetValue(pupil.PupilId, out var record);
            cells.Add(record?.SendFlags ?? string.Empty);
        }

        return cells;
    }
}
