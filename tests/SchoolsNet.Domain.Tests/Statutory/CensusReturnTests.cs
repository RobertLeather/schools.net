using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Statutory;

namespace SchoolsNet.Domain.Tests.Statutory;

public sealed class CensusReturnTests
{
    [Fact]
    public void Collect_from_pupil_snapshots_without_rekeying()
    {
        var userId = Guid.CreateVersion7();
        var census = CensusReturn.Create(
            CensusReturnTypes.SchoolCensus,
            "2026/2027",
            new DateOnly(2026, 10, 1),
            userId);
        var pupilId = Guid.CreateVersion7();

        census.CollectFrom([
            new CensusPupilSnapshot(
                pupilId,
                "Alice",
                "Oakley",
                "A123456789012",
                new DateOnly(2016, 3, 4),
                "Y3",
                "3A",
                PupilStatuses.Active,
                "fsm",
                10,
                9,
                "sen_support")
        ]);

        Assert.Equal(CensusReturnStatuses.Collected, census.Status);
        var member = Assert.Single(census.Members);
        Assert.Equal("A123456789012", member.Upn);
        Assert.Equal("fsm", member.FsmEligibility);
        Assert.Equal("10", member.SessionsPossible);
        Assert.Single(census.DomainEvents.OfType<CensusReturnCollected>());
    }

    [Fact]
    public void Override_is_audited_and_used_as_effective_value()
    {
        var userId = Guid.CreateVersion7();
        var census = OpenCollected(userId);
        var member = census.Members[0];

        census.OverrideField(member.Id, CensusFieldNames.YearGroup, "Y4", "Year group corrected from MIS", userId);

        Assert.Equal("Y4", member.GetEffective(CensusFieldNames.YearGroup, census.Overrides));
        var ov = Assert.Single(census.Overrides);
        Assert.Equal("Y3", ov.PreviousValue);
        Assert.Equal("Y4", ov.OverrideValue);
        Assert.Single(census.DomainEvents.OfType<CensusFieldOverridden>());
    }

    [Fact]
    public void Validate_flags_missing_upn_as_error()
    {
        var userId = Guid.CreateVersion7();
        var census = CensusReturn.Create(
            CensusReturnTypes.SchoolCensus,
            "2026/2027",
            new DateOnly(2026, 10, 1),
            userId);
        census.CollectFrom([
            new CensusPupilSnapshot(
                Guid.CreateVersion7(),
                "Nina",
                "Oaklow",
                null,
                new DateOnly(2016, 7, 2),
                "Y3",
                "3A",
                PupilStatuses.Active,
                "fsm",
                8,
                4,
                null)
        ]);

        var issues = CensusValidator.Validate(census);
        census.ApplyValidation(issues);

        Assert.Contains(census.Issues, i => i.Code == "CENSUS_PUPIL_UPN" && i.Severity == CensusSeverities.Error);
        Assert.Equal(CensusReturnStatuses.Validated, census.Status);
    }

    [Fact]
    public void Submit_requires_validation_without_errors()
    {
        var userId = Guid.CreateVersion7();
        var census = OpenCollected(userId);
        census.ApplyValidation(CensusValidator.Validate(census));
        var xml = CensusArtefactBuilder.Build(census, "Oak Primary", "100001", "999/2001");

        census.Submit(xml, userId);

        Assert.Equal(CensusReturnStatuses.Submitted, census.Status);
        Assert.Contains("SchoolCensus", census.SubmissionArtefact, StringComparison.Ordinal);
        Assert.Contains("A123456789012", census.SubmissionArtefact, StringComparison.Ordinal);
        Assert.Single(census.DomainEvents.OfType<CensusReturnSubmitted>());
    }

    [Fact]
    public void Submit_rejects_error_issues()
    {
        var userId = Guid.CreateVersion7();
        var census = CensusReturn.Create(
            CensusReturnTypes.SchoolCensus,
            "2026/2027",
            new DateOnly(2026, 10, 1),
            userId);
        census.CollectFrom([
            new CensusPupilSnapshot(
                Guid.CreateVersion7(), "Tom", "Oaks", null, null, null, null, "active", "none", 0, 0, null)
        ]);
        census.ApplyValidation(CensusValidator.Validate(census));

        var ex = Assert.Throws<InvalidOperationException>(() => census.Submit("<xml />", userId));
        Assert.Contains("validation errors", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Workforce_validate_requires_staff_code()
    {
        var userId = Guid.CreateVersion7();
        var census = CensusReturn.Create(
            CensusReturnTypes.SchoolWorkforce,
            "2026/2027",
            new DateOnly(2026, 11, 5),
            userId);
        census.CollectFrom([
            new CensusStaffSnapshot(Guid.CreateVersion7(), "Pat", "River", null, new DateOnly(2020, 1, 1), "active", null)
        ]);

        var issues = CensusValidator.Validate(census);

        Assert.Contains(issues, i => i.Code == "SWF_STAFF_CODE");
    }

    private static CensusReturn OpenCollected(Guid userId)
    {
        var census = CensusReturn.Create(
            CensusReturnTypes.SchoolCensus,
            "2026/2027",
            new DateOnly(2026, 10, 1),
            userId);
        census.CollectFrom([
            new CensusPupilSnapshot(
                Guid.CreateVersion7(),
                "Alice",
                "Oakley",
                "A123456789012",
                new DateOnly(2016, 3, 4),
                "Y3",
                "3A",
                PupilStatuses.Active,
                "fsm",
                10,
                9,
                "sen_support")
        ]);
        return census;
    }
}
