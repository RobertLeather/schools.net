using SchoolsNet.Domain.Assessments;
using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Tests.Assessments;

public sealed class StatutoryAssessmentTests
{
    [Fact]
    public void Record_once_stores_result_against_pupil()
    {
        var pupilId = Guid.CreateVersion7();
        var userId = Guid.CreateVersion7();

        var result = StatutoryAssessmentResult.Record(
            pupilId,
            StatutoryAssessmentTypes.Phonics,
            "phonics",
            "2026/2027",
            "Wa",
            new DateOnly(2026, 6, 15),
            userId);

        Assert.Equal("Wa", result.Result);
        Assert.Equal(StatutoryAssessmentTypes.Phonics, result.AssessmentType);
        Assert.Single(result.DomainEvents.OfType<StatutoryAssessmentRecorded>());
    }

    [Fact]
    public void Submit_uses_stored_results_after_validation()
    {
        var pupil = Pupil.Create(
            PersonName.Create("Alice", "Oakley"),
            dateOfBirth: new DateOnly(2016, 3, 4),
            upn: "A123456789012",
            yearGroup: "Y3");
        var userId = Guid.CreateVersion7();
        var result = StatutoryAssessmentResult.Record(
            pupil.Id,
            StatutoryAssessmentTypes.Phonics,
            "phonics",
            "2026/2027",
            "Wa",
            new DateOnly(2026, 6, 15),
            userId);
        var submission = AssessmentSubmission.Create(
            StatutoryAssessmentTypes.Phonics,
            "2026/2027",
            [result.Id],
            userId);

        var issues = AssessmentValidator.Validate(submission, [result]);
        submission.ApplyValidation(issues);
        var xml = AssessmentArtefactBuilder.Build(
            submission,
            [result],
            new Dictionary<Guid, Pupil> { [pupil.Id] = pupil },
            "Oak Primary");
        submission.Submit(xml, userId);

        Assert.Empty(issues);
        Assert.Equal(AssessmentSubmissionStatuses.Submitted, submission.Status);
        Assert.Contains("Wa", submission.SubmissionArtefact, StringComparison.Ordinal);
        Assert.Contains("A123456789012", submission.SubmissionArtefact, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_errors_when_result_missing()
    {
        var userId = Guid.CreateVersion7();
        var submission = AssessmentSubmission.Create(
            StatutoryAssessmentTypes.KeyStage1,
            "2026/2027",
            [Guid.CreateVersion7()],
            userId);

        var issues = AssessmentValidator.Validate(submission, []);

        Assert.Contains(issues, i => i.Code == "ASM_MISSING_RESULT");
    }
}
