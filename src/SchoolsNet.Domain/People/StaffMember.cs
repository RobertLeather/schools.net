using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.People;

public sealed class StaffMember : AggregateRoot, ISoftDeletable
{
    public PersonName Name { get; private set; } = null!;
    public string? Email { get; private set; }
    public Guid? UserAccountId { get; private set; }
    public string? StaffCode { get; private set; }
    public DateOnly? StartDate { get; private set; }
    public string EmploymentStatus { get; private set; } = EmploymentStatuses.Active;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;

    private StaffMember()
    {
    }

    private StaffMember(
        Guid id,
        PersonName name,
        string? email,
        string? staffCode,
        DateOnly? startDate,
        string employmentStatus) : base(id)
    {
        Name = name;
        Email = email;
        StaffCode = staffCode;
        StartDate = startDate;
        EmploymentStatus = employmentStatus;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static StaffMember Create(
        PersonName name,
        string? email = null,
        string? staffCode = null,
        DateOnly? startDate = null,
        string employmentStatus = EmploymentStatuses.Active)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (string.IsNullOrWhiteSpace(employmentStatus))
        {
            throw new ArgumentException("Employment status is required.", nameof(employmentStatus));
        }

        return new StaffMember(
            Guid.CreateVersion7(),
            name,
            NormaliseEmail(email),
            NormaliseOptional(staffCode),
            startDate,
            employmentStatus.Trim());
    }

    public void LinkUserAccount(Guid userAccountId)
    {
        EnsureNotDeleted();

        if (userAccountId == Guid.Empty)
        {
            throw new ArgumentException("User account id is required.", nameof(userAccountId));
        }

        UserAccountId = userAccountId;
    }

    public void Update(
        PersonName name,
        string? email,
        string? staffCode,
        DateOnly? startDate,
        string employmentStatus)
    {
        EnsureNotDeleted();
        ArgumentNullException.ThrowIfNull(name);

        if (string.IsNullOrWhiteSpace(employmentStatus))
        {
            throw new ArgumentException("Employment status is required.", nameof(employmentStatus));
        }

        Name = name;
        Email = NormaliseEmail(email);
        StaffCode = NormaliseOptional(staffCode);
        StartDate = startDate;
        EmploymentStatus = employmentStatus.Trim();
    }

    public void SoftDelete()
    {
        if (IsDeleted)
        {
            return;
        }

        DeletedAt = DateTimeOffset.UtcNow;
        EmploymentStatus = EmploymentStatuses.Left;
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException("A deleted staff member cannot be modified.");
        }
    }

    private static string? NormaliseEmail(string? email) =>
        string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();

    private static string? NormaliseOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
