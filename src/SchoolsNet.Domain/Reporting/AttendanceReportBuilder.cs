using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Reporting;

/// <summary>RPT-01: attendance operational report from live MIS registers.</summary>
public static class AttendanceReportBuilder
{
    public static ReportResult Build(
        ReportPeriod period,
        IReadOnlyList<AttendanceRegister> registers,
        IReadOnlyDictionary<string, AttendanceCode> codes,
        IReadOnlyList<Pupil> pupils,
        IReadOnlyList<TeachingGroup> groups)
    {
        ArgumentNullException.ThrowIfNull(registers);
        ArgumentNullException.ThrowIfNull(codes);
        ArgumentNullException.ThrowIfNull(pupils);
        ArgumentNullException.ThrowIfNull(groups);

        var rates = AttendanceCohortCalculator.Calculate(registers, codes, pupils, groups);
        var pupilRows = rates.Pupils
            .Select(p => (IReadOnlyList<string>)
            [
                p.FamilyName,
                p.GivenName,
                p.YearGroup ?? "—",
                p.RegistrationGroup ?? "—",
                p.PresentSessions.ToString(),
                p.PossibleSessions.ToString(),
                FormatRate(p.Rate)
            ])
            .ToList();

        var yearRows = rates.Years
            .Select(y => (IReadOnlyList<string>)
            [
                y.YearGroup,
                y.PresentSessions.ToString(),
                y.PossibleSessions.ToString(),
                FormatRate(y.Rate)
            ])
            .ToList();

        var tables = new List<ReportTable>
        {
            new(
                "Pupils",
                [
                    new ReportColumn("familyName", "Family name"),
                    new ReportColumn("givenName", "Given name"),
                    new ReportColumn("yearGroup", "Year group"),
                    new ReportColumn("registrationGroup", "Registration group"),
                    new ReportColumn("present", "Sessions present"),
                    new ReportColumn("possible", "Sessions possible"),
                    new ReportColumn("rate", "Attendance rate")
                ],
                pupilRows,
                new Dictionary<string, string>
                {
                    ["overallRate"] = FormatRate(rates.Overall.Rate),
                    ["present"] = rates.Overall.PresentSessions.ToString(),
                    ["possible"] = rates.Overall.PossibleSessions.ToString()
                }),
            new(
                "Year groups",
                [
                    new ReportColumn("yearGroup", "Year group"),
                    new ReportColumn("present", "Sessions present"),
                    new ReportColumn("possible", "Sessions possible"),
                    new ReportColumn("rate", "Attendance rate")
                ],
                yearRows)
        };

        return new ReportResult(
            ReportIds.Attendance,
            "Attendance report",
            ReportCategories.Operational,
            period.From,
            period.To,
            includedSensitiveFields: false,
            tables);
    }

    internal static string FormatRate(decimal rate) =>
        rate.ToString("0.0%");
}
