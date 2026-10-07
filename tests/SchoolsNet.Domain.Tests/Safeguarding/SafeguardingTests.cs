using SchoolsNet.Domain.Safeguarding;

namespace SchoolsNet.Domain.Tests.Safeguarding;

public sealed class SafeguardingTests
{
    [Fact]
    public void SendPlan_stores_type_and_updates()
    {
        var pupilId = Guid.CreateVersion7();
        var plan = SendPlan.Create(pupilId, SendPlanTypes.Ehcp, " Literacy outcomes ", new DateOnly(2026, 12, 1));

        Assert.Equal(pupilId, plan.PupilId);
        Assert.Equal(SendPlanTypes.Ehcp, plan.PlanType);
        Assert.Equal("Literacy outcomes", plan.Summary);

        plan.Update("Updated summary", new DateOnly(2027, 1, 15), ConcernStatuses.Closed);
        Assert.Equal("Updated summary", plan.Summary);
        Assert.Equal(ConcernStatuses.Closed, plan.Status);
    }

    [Fact]
    public void SafeguardingConcern_holds_notes_and_can_link_incident()
    {
        var concern = SafeguardingConcern.Record(
            Guid.CreateVersion7(),
            DateTimeOffset.UtcNow,
            "attendance_welfare",
            "Follow up unexplained absences.",
            Guid.CreateVersion7());

        Assert.Equal(ConcernStatuses.Open, concern.Status);
        var incidentId = Guid.CreateVersion7();
        concern.LinkIncident(incidentId);
        Assert.Equal(incidentId, concern.LinkedIncidentId);
        concern.Close();
        Assert.Equal(ConcernStatuses.Closed, concern.Status);
    }
}
