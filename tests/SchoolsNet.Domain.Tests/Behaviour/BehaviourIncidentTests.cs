using SchoolsNet.Domain.Behaviour;

namespace SchoolsNet.Domain.Tests.Behaviour;

public sealed class BehaviourIncidentTests
{
    [Fact]
    public void Log_requires_at_least_one_pupil_and_records_outcome()
    {
        var userId = Guid.CreateVersion7();
        var pupilId = Guid.CreateVersion7();

        Assert.Throws<ArgumentException>(() =>
            BehaviourIncident.Log(DateTimeOffset.UtcNow, "Hall", "disruption", "Noise", userId, []));

        var incident = BehaviourIncident.Log(
            DateTimeOffset.UtcNow,
            "Hall",
            "disruption",
            "Talking over the teacher.",
            userId,
            [(pupilId, InvolvementRoles.Subject)]);

        Assert.Equal(IncidentStatuses.Open, incident.Status);
        Assert.Equal(pupilId, Assert.Single(incident.Involvements).PupilId);
        Assert.Single(incident.DomainEvents.OfType<BehaviourIncidentLogged>());

        var outcome = incident.RecordOutcome("Restorative conversation", userId, "Break detention", "Completed");
        Assert.Equal("Restorative conversation", outcome.Action);
        Assert.Single(incident.Outcomes);

        incident.Close();
        Assert.Equal(IncidentStatuses.Closed, incident.Status);
        incident.Reopen();
        Assert.Equal(IncidentStatuses.Open, incident.Status);
    }

    [Fact]
    public void LinkSafeguardingConcern_stores_id()
    {
        var incident = BehaviourIncident.Log(
            DateTimeOffset.UtcNow,
            "Yard",
            "physical",
            "Push in the line.",
            Guid.CreateVersion7(),
            [(Guid.CreateVersion7(), InvolvementRoles.Subject)]);
        var concernId = Guid.CreateVersion7();

        incident.LinkSafeguardingConcern(concernId);

        Assert.Equal(concernId, incident.LinkedSafeguardingConcernId);
    }
}
