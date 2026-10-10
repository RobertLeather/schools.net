using SchoolsNet.Domain.Analytics;
using SchoolsNet.Domain.Exams;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Progress;

namespace SchoolsNet.Domain.Tests.Progress;

public sealed class SecondaryComponentTests
{
    [Theory]
    [InlineData("Y7", "ks3")]
    [InlineData("Year 9", "ks3")]
    [InlineData("10", "ks4")]
    [InlineData("Y11", "ks4")]
    [InlineData("Y12", "ks5")]
    [InlineData("13", "ks5")]
    [InlineData("Y6", null)]
    public void Year_groups_map_to_secondary_key_stages(string yearGroup, string? keyStage)
    {
        Assert.Equal(keyStage, SecondaryFramework.KeyStageForYearGroup(yearGroup));
        Assert.Equal(keyStage is not null, SecondaryFramework.IsSecondaryYearGroup(yearGroup));
    }

    [Fact]
    public void Ks4_grade_below_target_by_two_needs_intervention()
    {
        Assert.Equal(ProgressStatuses.WellBelow, ProgressStatuses.Compare(SecondaryKeyStages.KeyStage4, "4", "6"));
        Assert.Equal(ProgressStatuses.Below, ProgressStatuses.Compare(SecondaryKeyStages.KeyStage4, "5", "6"));
        Assert.Equal(ProgressStatuses.OnTrack, ProgressStatuses.Compare(SecondaryKeyStages.KeyStage4, "6", "6"));
        Assert.Equal(ProgressStatuses.Ahead, ProgressStatuses.Compare(SecondaryKeyStages.KeyStage5, "a*", "a"));
        Assert.False(ProgressGrades.IsValid(SecondaryKeyStages.KeyStage4, "a"));
    }

    [Fact]
    public void Progress_board_tracks_subjects_across_year_groups()
    {
        var user = Guid.CreateVersion7();
        var year7 = Pupil.Create(PersonName.Create("Sam", "Brook"), yearGroup: "Y7");
        var year10 = Pupil.Create(PersonName.Create("Bob", "Rivers"), yearGroup: "Y10");
        var primary = Pupil.Create(PersonName.Create("Alice", "Oakley"), yearGroup: "Y3");
        var low = ProgressRecord.Record(
            year10.Id, ProgressSubjects.English, "2026/2027", ProgressCheckpoints.Autumn,
            SecondaryKeyStages.KeyStage4, "Y10", "4", "6", ProgressEfforts.RequiresImprovement, user);
        var onTrack = ProgressRecord.Record(
            year7.Id, ProgressSubjects.English, "2026/2027", ProgressCheckpoints.Autumn,
            SecondaryKeyStages.KeyStage3, "Y7", "3", "3", ProgressEfforts.Good, user);

        var board = ProgressBoardBuilder.Build(
            [year7, year10, primary],
            [low, onTrack],
            "2026/2027",
            ProgressCheckpoints.Autumn,
            yearGroup: null,
            subject: ProgressSubjects.English);

        Assert.Equal(2, board.Rows.Count);
        Assert.DoesNotContain(board.Rows, r => r.FamilyName == "Oakley");
        Assert.Equal(1, board.InterventionPupilCount);
        Assert.Contains(board.Rows, r => r.FamilyName == "Rivers" && r.NeedsIntervention);
        Assert.Contains(board.Rows, r => r.FamilyName == "Brook" && r.KeyStage == SecondaryKeyStages.KeyStage3 && !r.NeedsIntervention);
    }

    [Fact]
    public void Analytics_hides_candidates_with_an_open_intervention_and_builds_sef_lines()
    {
        var user = Guid.CreateVersion7();
        var bob = Pupil.Create(PersonName.Create("Bob", "Rivers"), yearGroup: "Y10");
        var maya = Pupil.Create(PersonName.Create("Maya", "Riverton"), yearGroup: "Y10");
        var records = new List<ProgressRecord>
        {
            ProgressRecord.Record(bob.Id, ProgressSubjects.English, "2026/2027", ProgressCheckpoints.Autumn, SecondaryKeyStages.KeyStage4, "Y10", "4", "6", ProgressEfforts.Good, user),
            ProgressRecord.Record(maya.Id, ProgressSubjects.English, "2026/2027", ProgressCheckpoints.Autumn, SecondaryKeyStages.KeyStage4, "Y10", "5", "5", ProgressEfforts.Good, user),
            ProgressRecord.Record(bob.Id, ProgressSubjects.Maths, "2026/2027", ProgressCheckpoints.Autumn, SecondaryKeyStages.KeyStage4, "Y10", "7", "6", ProgressEfforts.Good, user),
            ProgressRecord.Record(maya.Id, ProgressSubjects.Maths, "2026/2027", ProgressCheckpoints.Autumn, SecondaryKeyStages.KeyStage4, "Y10", "6", "6", ProgressEfforts.Excellent, user)
        };
        var open = AnalyticsIntervention.Open(
            bob.Id, ProgressSubjects.English, "2026/2027", SecondaryKeyStages.KeyStage4,
            "Two grades below target.", "Weekly English group.", user);

        var snapshot = AnalyticsSnapshotBuilder.Build([bob, maya], records, [open], "2026/2027", ProgressCheckpoints.Autumn);

        Assert.DoesNotContain(snapshot.Candidates, c => c.PupilId == bob.Id && c.Subject == ProgressSubjects.English);
        Assert.Contains(snapshot.SefLines, l => l.Subject == ProgressSubjects.English && l.Judgement == SefJudgements.AreaForDevelopment);
        Assert.Contains(snapshot.SefLines, l => l.Subject == ProgressSubjects.Maths && l.Judgement == SefJudgements.Strength);
        var ks4 = snapshot.KeyStages.Single(k => k.KeyStage == SecondaryKeyStages.KeyStage4);
        Assert.Equal(2, ks4.PupilCount);
        Assert.Equal(0, snapshot.KeyStages.Single(k => k.KeyStage == SecondaryKeyStages.KeyStage3).PupilCount);
    }

    [Fact]
    public void Closed_intervention_cannot_be_closed_again()
    {
        var user = Guid.CreateVersion7();
        var intervention = AnalyticsIntervention.Open(
            Guid.CreateVersion7(), ProgressSubjects.Science, "2026/2027", SecondaryKeyStages.KeyStage3,
            "Below target.", "Tutor check-in.", user);
        intervention.Close(user);
        Assert.False(intervention.IsOpen);
        Assert.Throws<InvalidOperationException>(() => intervention.Close(user));
    }

    [Fact]
    public void Exam_entry_accepts_summer_series_and_blocks_result_after_withdrawal()
    {
        var user = Guid.CreateVersion7();
        var pupilId = Guid.CreateVersion7();
        var entry = ExamEntry.Enter(
            pupilId, "GCSE", ProgressSubjects.Maths, "summer 2027", "1ma1", SecondaryKeyStages.KeyStage4, user);
        Assert.Equal("2027-06", entry.Series);
        Assert.Equal("1MA1", entry.EntryCode);
        Assert.Throws<ArgumentException>(() => ExamSeries.Normalise("2027"));
        Assert.Throws<ArgumentException>(() => ExamEntry.Enter(
            pupilId, ExamQualifications.Gcse, ProgressSubjects.Maths, "2027-06", "1MA1", SecondaryKeyStages.KeyStage3, user));

        entry.Withdraw(user);
        Assert.Equal(ExamEntryStatuses.Withdrawn, entry.Status);
        Assert.Throws<InvalidOperationException>(() => entry.RecordResult("7", user));
    }

    [Fact]
    public void A_level_result_uses_the_ks5_scale()
    {
        var user = Guid.CreateVersion7();
        var entry = ExamEntry.Enter(
            Guid.CreateVersion7(), ExamQualifications.ALevel, ProgressSubjects.Maths, "2027-06", "9MA0",
            SecondaryKeyStages.KeyStage5, user);
        entry.RecordResult("A*", user);
        Assert.Equal("a*", entry.ResultGrade);
        Assert.Equal(ExamEntryStatuses.Resulted, entry.Status);
        Assert.Throws<InvalidOperationException>(() => entry.Withdraw(user));
    }
}
