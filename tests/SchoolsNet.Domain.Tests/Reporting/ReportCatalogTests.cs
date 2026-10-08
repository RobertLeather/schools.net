using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Reporting;

namespace SchoolsNet.Domain.Tests.Reporting;

public sealed class ReportCatalogTests
{
    [Fact]
    public void Teacher_can_run_operational_attendance_not_slt_or_mat()
    {
        var teacher = new[] { RoleNames.Teacher };
        Assert.Contains(ReportCatalog.ForRoles(teacher), r => r.Id == ReportIds.Attendance);
        Assert.Contains(ReportCatalog.ForRoles(teacher), r => r.Id == ReportIds.Behaviour);
        Assert.Contains(ReportCatalog.ForRoles(teacher), r => r.Id == ReportIds.Meals);
        Assert.DoesNotContain(ReportCatalog.ForRoles(teacher), r => r.Id == ReportIds.CensusReadiness);
        Assert.DoesNotContain(ReportCatalog.ForRoles(teacher), r => r.Id == ReportIds.SltSummary);
        Assert.DoesNotContain(ReportCatalog.ForRoles(teacher), r => r.Id == ReportIds.MatSummary);
    }

    [Fact]
    public void Slt_can_run_decision_summary_not_mat_aggregate()
    {
        var slt = new[] { RoleNames.Slt };
        Assert.Contains(ReportCatalog.ForRoles(slt), r => r.Id == ReportIds.SltSummary);
        Assert.Contains(ReportCatalog.ForRoles(slt), r => r.Id == ReportIds.CensusReadiness);
        Assert.DoesNotContain(ReportCatalog.ForRoles(slt), r => r.Id == ReportIds.MatSummary);
    }

    [Fact]
    public void Mat_leader_can_run_mat_summary()
    {
        var roles = new[] { RoleNames.MatLeader };
        var mat = Assert.Single(ReportCatalog.ForRoles(roles), r => r.Id == ReportIds.MatSummary);
        Assert.True(mat.IsMatAggregate);
        Assert.True(ReportAccess.CanRun(mat, roles));
    }

    [Fact]
    public void Period_rejects_inverted_range()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            ReportPeriod.Create(new DateOnly(2026, 10, 8), new DateOnly(2026, 10, 1)));
        Assert.Contains("end date", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
