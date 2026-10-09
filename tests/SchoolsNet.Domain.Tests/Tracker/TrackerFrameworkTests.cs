using SchoolsNet.Domain.Assessments;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Tracker;

namespace SchoolsNet.Domain.Tests.Tracker;

public sealed class TrackerFrameworkTests
{
    [Theory]
    [InlineData("R", "eyfs")]
    [InlineData("Reception", "eyfs")]
    [InlineData("Y1", "ks1")]
    [InlineData("Year 2", "ks1")]
    [InlineData("Y3", "ks2")]
    [InlineData("6", "ks2")]
    [InlineData("Y10", null)]
    public void Year_groups_map_to_primary_key_stages(string yearGroup, string? keyStage)
    {
        Assert.Equal(keyStage, TrackerFramework.KeyStageForYearGroup(yearGroup));
        Assert.Equal(keyStage is not null, TrackerFramework.IsPrimaryYearGroup(yearGroup));
    }

    [Fact]
    public void Ks1_includes_phonics_ks2_does_not()
    {
        Assert.Contains(TrackerSubjects.Phonics, TrackerFramework.SubjectsForYearGroup("Y1"));
        Assert.DoesNotContain(TrackerSubjects.Phonics, TrackerFramework.SubjectsForYearGroup("Y3"));
    }

    [Fact]
    public void Phonics_wa_maps_to_expected_and_wt_is_a_gap()
    {
        var pupil = Pupil.Create(PersonName.Create("Alice", "Oakley"), yearGroup: "Y1");
        var wa = StatutoryAssessmentResult.Record(
            pupil.Id, StatutoryAssessmentTypes.Phonics, "phonics", "2026/2027", "Wa",
            new DateOnly(2026, 6, 15), Guid.CreateVersion7());
        var wt = StatutoryAssessmentResult.Record(
            pupil.Id, StatutoryAssessmentTypes.Phonics, "phonics", "2026/2027", "Wt",
            new DateOnly(2026, 6, 15), Guid.CreateVersion7());

        var expected = StatutoryTrackerMapper.Map(wa);
        var gap = StatutoryTrackerMapper.Map(wt);
        Assert.Equal(TrackerSubjects.Phonics, expected!.Subject);
        Assert.Equal(TrackerOutcomes.Expected, expected.Outcome);
        Assert.Equal(TrackerOutcomes.WorkingTowards, gap!.Outcome);
        Assert.True(TrackerOutcomes.IsBelowExpected(gap.Outcome));
    }

    [Fact]
    public void Grid_surfaces_gaps_from_formative_and_statutory_feed()
    {
        var pupil = Pupil.Create(PersonName.Create("Nina", "Oaklow"), yearGroup: "Y3");
        var user = Guid.CreateVersion7();
        var reading = TrackerJudgement.Record(
            pupil.Id, TrackerSubjects.Reading, "2026/2027", TrackerTerms.Autumn,
            TrackerOutcomes.WorkingTowards, TrackerSources.Formative, user);
        var statutory = StatutoryAssessmentResult.Record(
            pupil.Id, StatutoryAssessmentTypes.KeyStage2, TrackerSubjects.Maths, "2026/2027", "EXS",
            new DateOnly(2026, 6, 15), user);

        var grid = TrackerGridBuilder.Build(null, [pupil], [reading], [statutory], "2026/2027", TrackerTerms.Autumn);
        Assert.Equal(1, grid.GapPupilCount);
        var row = Assert.Single(grid.Rows);
        Assert.True(row.HasGap);
        Assert.Contains(row.Cells, c => c.Subject == TrackerSubjects.Reading && c.IsGap);
        Assert.Contains(row.Cells, c => c.Subject == TrackerSubjects.Maths && c.Outcome == TrackerOutcomes.Expected && c.FromStatutoryFeed);
    }

    [Fact]
    public void Ingest_does_not_overwrite_formative_judgements()
    {
        var pupil = Pupil.Create(PersonName.Create("Tom", "Oaks"), yearGroup: "Y2");
        var user = Guid.CreateVersion7();
        var formative = TrackerJudgement.Record(
            pupil.Id, TrackerSubjects.Phonics, "2026/2027", TrackerTerms.Summer,
            TrackerOutcomes.Expected, TrackerSources.Formative, user);
        var statutory = StatutoryAssessmentResult.Record(
            pupil.Id, StatutoryAssessmentTypes.Phonics, "phonics", "2026/2027", "Wt",
            new DateOnly(2026, 6, 15), user);

        var plan = TrackerIngestor.Plan([statutory], [formative], user);
        Assert.Equal(0, plan.ChangeCount);
        Assert.Equal(1, plan.SkippedFormative);
        Assert.Throws<InvalidOperationException>(() =>
            formative.UpdateOutcome(TrackerOutcomes.Below, TrackerSources.Statutory, user, statutory.Id));
    }

    [Fact]
    public void Secondary_year_groups_are_excluded_from_the_grid()
    {
        var pupil = Pupil.Create(PersonName.Create("Bob", "Rivers"), yearGroup: "Y10");
        var grid = TrackerGridBuilder.Build(null, [pupil], [], [], "2026/2027", TrackerTerms.Autumn);
        Assert.Empty(grid.Rows);
        Assert.Equal(0, grid.GapPupilCount);
    }
}
