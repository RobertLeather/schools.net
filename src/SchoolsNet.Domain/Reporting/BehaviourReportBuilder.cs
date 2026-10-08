using SchoolsNet.Domain.Behaviour;
using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Reporting;

/// <summary>RPT-01 / RPT-04: behaviour operational report. Never includes safeguarding notes (SEC-08).</summary>
public static class BehaviourReportBuilder
{
    public const string SafeguardingNotesKey = "safeguardingNotes";

    public static ReportResult Build(
        ReportPeriod period,
        IReadOnlyList<BehaviourIncident> incidents,
        IReadOnlyList<Pupil> pupils,
        bool includeSensitiveFields)
    {
        ArgumentNullException.ThrowIfNull(incidents);
        ArgumentNullException.ThrowIfNull(pupils);

        var pupilMap = pupils.ToDictionary(p => p.Id);
        var byCategory = incidents
            .GroupBy(i => i.Category, StringComparer.OrdinalIgnoreCase)
            .Select(g => (IReadOnlyList<string>)[g.Key, g.Count().ToString()])
            .OrderBy(r => r[0])
            .ToList();
        var byStatus = incidents
            .GroupBy(i => i.Status, StringComparer.OrdinalIgnoreCase)
            .Select(g => (IReadOnlyList<string>)[g.Key, g.Count().ToString()])
            .OrderBy(r => r[0])
            .ToList();

        var incidentColumns = new List<ReportColumn>
        {
            new("occurredAt", "Occurred"),
            new("category", "Category"),
            new("status", "Status"),
            new("pupils", "Pupils")
        };
        if (includeSensitiveFields)
        {
            incidentColumns.Add(new ReportColumn("sendFlags", "SEND flags", Sensitive: true));
        }

        var incidentRows = incidents
            .OrderByDescending(i => i.OccurredAt)
            .Select(incident =>
            {
                var names = incident.Involvements
                    .Select(v => pupilMap.TryGetValue(v.PupilId, out var pupil)
                        ? $"{pupil.Name.FamilyName}, {pupil.Name.GivenName}"
                        : v.PupilId.ToString())
                    .ToList();
                var cells = new List<string>
                {
                    incident.OccurredAt.UtcDateTime.ToString("yyyy-MM-dd"),
                    incident.Category,
                    incident.Status,
                    string.Join("; ", names)
                };
                if (includeSensitiveFields)
                {
                    var flags = incident.Involvements
                        .Select(v => pupilMap.TryGetValue(v.PupilId, out var pupil) ? pupil.SendFlags : null)
                        .Where(f => !string.IsNullOrWhiteSpace(f))
                        .Distinct(StringComparer.OrdinalIgnoreCase);
                    cells.Add(string.Join("; ", flags));
                }

                return (IReadOnlyList<string>)cells;
            })
            .ToList();

        var tables = new List<ReportTable>
        {
            new(
                "By category",
                [
                    new ReportColumn("category", "Category"),
                    new ReportColumn("count", "Count")
                ],
                byCategory),
            new(
                "By status",
                [
                    new ReportColumn("status", "Status"),
                    new ReportColumn("count", "Count")
                ],
                byStatus),
            new("Incidents", incidentColumns, incidentRows)
        };

        var result = new ReportResult(
            ReportIds.Behaviour,
            "Behaviour report",
            ReportCategories.Operational,
            period.From,
            period.To,
            includeSensitiveFields,
            tables);

        if (result.Tables.SelectMany(t => t.Columns).Any(c => c.Key == SafeguardingNotesKey))
        {
            throw new InvalidOperationException("Behaviour reports must not include safeguarding note bodies.");
        }

        return result;
    }
}
