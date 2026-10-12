using SchoolsNet.Domain.Observe;

namespace SchoolsNet.Domain.Tests.Observe;

public sealed class ObserveTests
{
    [Fact]
    public void Observation_must_link_to_a_priority()
    {
        var user = Guid.CreateVersion7();
        var priority = ImprovementPriority.Open(
            "Improve writing",
            "Modelled writing in every English lesson.",
            "2026/2027",
            user);
        var observation = LessonObservation.Record(
            Guid.CreateVersion7(),
            user,
            priority.Id,
            DateTimeOffset.UtcNow,
            "Writing",
            "Y3",
            ObservationJudgements.Good,
            "Clear modelled write on the board.");

        Assert.Equal(priority.Id, observation.ImprovementPriorityId);
        Assert.Equal(ObservationJudgements.Good, observation.Judgement);
        Assert.Equal(ImprovementPriorityStatuses.Open, priority.Status);
    }

    [Fact]
    public void Closed_priority_cannot_close_again()
    {
        var priority = ImprovementPriority.Open(
            "Attendance",
            "Reduce persistent absence.",
            "2026/2027",
            Guid.CreateVersion7());
        priority.Close();
        Assert.Equal(ImprovementPriorityStatuses.Closed, priority.Status);
        Assert.Throws<InvalidOperationException>(() => priority.Close());
    }

    [Fact]
    public void Judgement_normalises_ofsted_style_values()
    {
        Assert.Equal(ObservationJudgements.RequiresImprovement, ObservationJudgements.Normalise("ri"));
        Assert.Equal(ObservationJudgements.Outstanding, ObservationJudgements.Normalise("1"));
        Assert.False(ObservationJudgements.IsValid("excellent"));
    }
}
