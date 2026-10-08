using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Behaviour;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Meals;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Reporting;
using SchoolsNet.Domain.Statutory;

namespace SchoolsNet.Domain.Tests.Reporting;

public sealed class ReportBuilderTests
{
    [Fact]
    public void Attendance_report_rates_come_from_live_registers()
    {
        var (period, group, pupil, registers, codes) = AttendanceFixture();
        var result = AttendanceReportBuilder.Build(period, registers, codes, [pupil], [group]);

        Assert.Equal(ReportIds.Attendance, result.ReportId);
        var pupils = result.Tables.Single(t => t.Title == "Pupils");
        var row = Assert.Single(pupils.Rows);
        Assert.Equal("Oakley", row[0]);
        Assert.Equal("100.0%", row[6]);
        Assert.False(result.IncludedSensitiveFields);
    }

    [Fact]
    public void Behaviour_report_never_includes_safeguarding_notes_and_hides_send_unless_authorised()
    {
        var period = ReportPeriod.Create(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 8));
        var pupil = Pupil.Create(PersonName.Create("Alice", "Oakley"), yearGroup: "Y3");
        pupil.SetProtectedInformation("EHCP", "do not leak this note");
        var staff = Guid.CreateVersion7();
        var incident = BehaviourIncident.Log(
            new DateTimeOffset(2026, 10, 7, 9, 0, 0, TimeSpan.Zero),
            "Playground",
            "disruption",
            "internal description",
            staff,
            [(pupil.Id, InvolvementRoles.Subject)]);

        var open = BehaviourReportBuilder.Build(period, [incident], [pupil], includeSensitiveFields: false);
        Assert.DoesNotContain(open.Tables.SelectMany(t => t.Columns), c => c.Key == BehaviourReportBuilder.SafeguardingNotesKey);
        Assert.DoesNotContain(open.Tables.SelectMany(t => t.Columns), c => c.Key == "sendFlags");
        Assert.DoesNotContain(open.Tables.SelectMany(t => t.Rows).SelectMany(r => r), cell => cell.Contains("do not leak"));

        var protectedRun = BehaviourReportBuilder.Build(period, [incident], [pupil], includeSensitiveFields: true);
        Assert.Contains(protectedRun.Tables.SelectMany(t => t.Columns), c => c.Key == "sendFlags" && c.Sensitive);
        Assert.Contains(protectedRun.Tables.Last().Rows.SelectMany(r => r), cell => cell.Contains("EHCP"));
        Assert.DoesNotContain(protectedRun.Tables.SelectMany(t => t.Rows).SelectMany(r => r), cell => cell.Contains("do not leak"));
    }

    [Fact]
    public void Census_readiness_marks_validated_without_errors_as_ready()
    {
        var period = ReportPeriod.Create(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 8));
        var user = Guid.CreateVersion7();
        var ready = CensusReturn.Create(CensusReturnTypes.SchoolCensus, "2026/27", new DateOnly(2026, 10, 2), user);
        ready.CollectFrom(Array.Empty<CensusPupilSnapshot>());
        ready.ApplyValidation([]);
        var draft = CensusReturn.Create(CensusReturnTypes.SchoolWorkforce, "2026/27", new DateOnly(2026, 10, 2), user);

        var result = CensusReadinessReportBuilder.Build(period, [ready, draft]);
        Assert.Contains(result.Tables[0].Rows, r => r[7] == "ready");
        Assert.Contains(result.Tables[0].Rows, r => r[7] == "not_ready");
        Assert.Equal("2", result.Tables[0].Summary["outstanding"]);
    }

    [Fact]
    public void Mat_summary_is_aggregates_only()
    {
        var period = ReportPeriod.Create(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 8));
        var snapshot = new SchoolAggregateSnapshot(
            Guid.CreateVersion7(),
            "oak",
            "Oak Primary",
            12,
            0.96m,
            1,
            2,
            3,
            1);

        var result = MatSummaryReportBuilder.Build(period, [snapshot]);
        var keys = result.Tables.SelectMany(t => t.Columns).Select(c => c.Key).ToList();
        Assert.DoesNotContain("familyName", keys);
        Assert.DoesNotContain("givenName", keys);
        Assert.DoesNotContain("sendFlags", keys);
        Assert.DoesNotContain(BehaviourReportBuilder.SafeguardingNotesKey, keys);
        Assert.Contains("oak", result.Tables[0].Rows[0]);
        Assert.Equal("12", result.Tables[0].Rows[0][2]);
    }

    [Fact]
    public void Csv_quotes_commas_and_pdf_is_a_valid_document()
    {
        var period = ReportPeriod.Create(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 8));
        var table = new ReportTable(
            "Pupils",
            [new ReportColumn("name", "Name"), new ReportColumn("note", "Note")],
            [["Oakley, Alice", "line\nbreak"]]);
        var result = new ReportResult(
            ReportIds.Attendance,
            "Attendance report",
            ReportCategories.Operational,
            period.From,
            period.To,
            false,
            [table]);

        var csv = ReportCsvExporter.Export(result);
        Assert.Contains("\"Oakley, Alice\"", csv);
        Assert.Contains("\"line\nbreak\"", csv);

        var pdf = ReportPdfExporter.Export(result);
        var header = System.Text.Encoding.ASCII.GetString(pdf, 0, 8);
        Assert.Equal("%PDF-1.4", header);
        Assert.Contains("%%EOF", System.Text.Encoding.ASCII.GetString(pdf));
    }

    [Fact]
    public void Report_run_records_authorised_execution()
    {
        var run = ReportRun.Record(
            ReportIds.Attendance,
            ReportCategories.Operational,
            new DateOnly(2026, 10, 1),
            new DateOnly(2026, 10, 8),
            ReportExportFormats.Csv,
            rowCount: 3,
            includedSensitiveFields: false,
            Guid.CreateVersion7());

        Assert.Equal(ReportIds.Attendance, run.ReportId);
        Assert.Equal(ReportExportFormats.Csv, run.Format);
        Assert.Single(run.DomainEvents.OfType<ReportRunRecorded>());
    }

    private static (
        ReportPeriod Period,
        TeachingGroup Group,
        Pupil Pupil,
        IReadOnlyList<AttendanceRegister> Registers,
        IReadOnlyDictionary<string, AttendanceCode> Codes)
        AttendanceFixture()
    {
        var period = ReportPeriod.Create(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 8));
        var group = TeachingGroup.Create("3A", "3A", GroupTypes.Registration, "Y3");
        var pupil = Pupil.Create(PersonName.Create("Alice", "Oakley"), yearGroup: "Y3", registrationGroup: "3A");
        var user = Guid.CreateVersion7();
        var register = AttendanceRegister.Open(group.Id, new DateOnly(2026, 10, 7), "AM", user);
        register.HydrateMarks([AttendanceMark.Create(register.Id, pupil.Id, "/", null, user)]);
        var codes = AttendanceCode.SeedStatutory().ToDictionary(c => c.Code, StringComparer.Ordinal);
        return (period, group, pupil, [register], codes);
    }
}
