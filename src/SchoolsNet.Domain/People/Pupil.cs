using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.People;

public sealed class Pupil : AggregateRoot, ISoftDeletable
{
    public PersonName Name { get; private set; } = null!;
    public DateOnly? DateOfBirth { get; private set; }
    public string? Upn { get; private set; }
    public Guid? YearId { get; private set; }

    /// <summary>
    /// Resolved school-year name from the platform year lookup. Not stored on the pupil table.
    /// </summary>
    public string? YearGroup { get; private set; }
    public string? RegistrationGroup { get; private set; }
    public string Status { get; private set; } = PupilStatuses.Active;
    public string? SendFlags { get; private set; }
    public string? SafeguardingNotes { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;

    private Pupil()
    {
    }

    private Pupil(
        Guid id,
        PersonName name,
        DateOnly? dateOfBirth,
        string? upn,
        Guid? yearId,
        string? yearGroup,
        string? registrationGroup,
        string status) : base(id)
    {
        Name = name;
        DateOfBirth = dateOfBirth;
        Upn = upn;
        YearId = yearId;
        YearGroup = yearGroup;
        RegistrationGroup = registrationGroup;
        Status = status;
        var now = DateTimeOffset.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public static Pupil Create(
        PersonName name,
        DateOnly? dateOfBirth = null,
        string? upn = null,
        Guid? yearId = null,
        string? registrationGroup = null,
        string status = PupilStatuses.Active,
        string? yearGroup = null)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (string.IsNullOrWhiteSpace(status))
        {
            throw new ArgumentException("Status is required.", nameof(status));
        }

        var pupil = new Pupil(
            Guid.CreateVersion7(),
            name,
            dateOfBirth,
            NormaliseOptional(upn),
            NormaliseYearId(yearId),
            NormaliseOptional(yearGroup),
            NormaliseOptional(registrationGroup),
            status.Trim());

        pupil.Raise(new PupilCreated(pupil.Id, name.GivenName, name.FamilyName));
        return pupil;
    }

    public void UpdateIdentity(PersonName name, DateOnly? dateOfBirth, string? upn, string? status = null)
    {
        EnsureNotDeleted();
        ArgumentNullException.ThrowIfNull(name);

        Name = name;
        DateOfBirth = dateOfBirth;
        Upn = NormaliseOptional(upn);
        if (!string.IsNullOrWhiteSpace(status))
        {
            Status = status.Trim();
        }

        Touch();
    }

    public void AssignGroups(Guid? yearId, string? registrationGroup, string? yearGroup = null)
    {
        EnsureNotDeleted();
        YearId = NormaliseYearId(yearId);
        YearGroup = NormaliseOptional(yearGroup);
        RegistrationGroup = NormaliseOptional(registrationGroup);
        Touch();
    }

    /// <summary>Sets the resolved year name after loading from storage. Does not change <see cref="UpdatedAt"/>.</summary>
    public void ApplyYearName(string? yearGroup) =>
        YearGroup = NormaliseOptional(yearGroup);

    /// <summary>REC-04 / SEC-08 hooks: SEND flags and safeguarding notes (restricted roles).</summary>
    public void SetProtectedInformation(string? sendFlags, string? safeguardingNotes)
    {
        EnsureNotDeleted();
        SendFlags = NormaliseOptional(sendFlags);
        SafeguardingNotes = NormaliseOptional(safeguardingNotes);
        Touch();
    }

    public void SoftDelete()
    {
        if (IsDeleted)
        {
            return;
        }

        DeletedAt = DateTimeOffset.UtcNow;
        Status = PupilStatuses.Left;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException("A deleted pupil cannot be modified.");
        }
    }

    private static string? NormaliseOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Guid? NormaliseYearId(Guid? yearId) =>
        yearId is Guid id && id != Guid.Empty ? id : null;
}
