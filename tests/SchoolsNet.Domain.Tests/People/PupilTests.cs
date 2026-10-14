using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Tests.People;

public sealed class PupilTests
{
    private static PersonName SampleName() => PersonName.Create("Jamie", "Smith");

    [Fact]
    public void Create_initialises_active_pupil_and_raises_event()
    {
        var name = SampleName();
        var dob = new DateOnly(2012, 3, 15);

        var yearId = Guid.CreateVersion7();
        var pupil = Pupil.Create(name, dob, " H80123456789 ", yearId, "7A", yearGroup: "Year 7");

        Assert.Equal(name, pupil.Name);
        Assert.Equal(dob, pupil.DateOfBirth);
        Assert.Equal("H80123456789", pupil.Upn);
        Assert.Equal(yearId, pupil.YearId);
        Assert.Equal("Year 7", pupil.YearGroup);
        Assert.Equal("7A", pupil.RegistrationGroup);
        Assert.Equal(PupilStatuses.Active, pupil.Status);
        Assert.False(pupil.IsDeleted);
        Assert.Null(pupil.DeletedAt);

        var created = Assert.Single(pupil.DomainEvents.OfType<PupilCreated>());
        Assert.Equal(pupil.Id, created.PupilId);
        Assert.Equal("Jamie", created.GivenName);
        Assert.Equal("Smith", created.FamilyName);
    }

    [Fact]
    public void Create_rejects_null_name()
    {
        Assert.Throws<ArgumentNullException>(() => Pupil.Create(null!));
    }

    [Fact]
    public void Create_rejects_blank_status()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            Pupil.Create(SampleName(), status: "  "));

        Assert.Equal("status", ex.ParamName);
    }

    [Fact]
    public void UpdateIdentity_updates_name_dob_upn_and_optional_status()
    {
        var pupil = Pupil.Create(SampleName(), new DateOnly(2012, 1, 1), "OLD");
        var updatedAtBefore = pupil.UpdatedAt;
        var newName = PersonName.Create("Jordan", "Smith", "Jo");

        pupil.UpdateIdentity(newName, new DateOnly(2012, 6, 1), " NEWUPN ", PupilStatuses.Left);

        Assert.Equal(newName, pupil.Name);
        Assert.Equal(new DateOnly(2012, 6, 1), pupil.DateOfBirth);
        Assert.Equal("NEWUPN", pupil.Upn);
        Assert.Equal(PupilStatuses.Left, pupil.Status);
        Assert.True(pupil.UpdatedAt >= updatedAtBefore);
    }

    [Fact]
    public void AssignGroups_trims_or_clears_groups()
    {
        var yearEight = Guid.CreateVersion7();
        var yearNine = Guid.CreateVersion7();
        var pupil = Pupil.Create(SampleName(), yearId: yearEight, registrationGroup: "8B", yearGroup: "Year 8");

        pupil.AssignGroups(yearNine, " 9C ", " Year 9 ");
        Assert.Equal(yearNine, pupil.YearId);
        Assert.Equal("Year 9", pupil.YearGroup);
        Assert.Equal("9C", pupil.RegistrationGroup);

        pupil.AssignGroups(null, null, "  ");
        Assert.Null(pupil.YearId);
        Assert.Null(pupil.YearGroup);
        Assert.Null(pupil.RegistrationGroup);
    }

    [Fact]
    public void SoftDelete_sets_left_status_and_timestamp()
    {
        var pupil = Pupil.Create(SampleName());

        pupil.SoftDelete();

        Assert.True(pupil.IsDeleted);
        Assert.NotNull(pupil.DeletedAt);
        Assert.Equal(PupilStatuses.Left, pupil.Status);
    }

    [Fact]
    public void SoftDelete_is_idempotent()
    {
        var pupil = Pupil.Create(SampleName());
        pupil.SoftDelete();
        var deletedAt = pupil.DeletedAt;

        pupil.SoftDelete();

        Assert.Equal(deletedAt, pupil.DeletedAt);
    }

    [Fact]
    public void UpdateIdentity_rejects_deleted_pupil()
    {
        var pupil = Pupil.Create(SampleName());
        pupil.SoftDelete();

        var ex = Assert.Throws<InvalidOperationException>(() =>
            pupil.UpdateIdentity(SampleName(), null, null));

        Assert.Contains("deleted", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SetProtectedInformation_stores_send_and_safeguarding_fields()
    {
        var pupil = Pupil.Create(SampleName());

        pupil.SetProtectedInformation(" EHCP ", " Restricted note ");

        Assert.Equal("EHCP", pupil.SendFlags);
        Assert.Equal("Restricted note", pupil.SafeguardingNotes);
    }

    [Fact]
    public void AssignGroups_rejects_deleted_pupil()
    {
        var pupil = Pupil.Create(SampleName());
        pupil.SoftDelete();

        Assert.Throws<InvalidOperationException>(() => pupil.AssignGroups(Guid.CreateVersion7(), "7A"));
    }
}
