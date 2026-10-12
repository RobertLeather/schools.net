using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Observe;

/// <summary>OBS-01: a school improvement priority that lesson observations can link to.</summary>
public sealed class ImprovementPriority : AggregateRoot
{
    public string Title { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public string AcademicYear { get; private set; } = null!;
    public string Status { get; private set; } = ImprovementPriorityStatuses.Open;
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private ImprovementPriority()
    {
    }

    private ImprovementPriority(
        Guid id,
        string title,
        string description,
        string academicYear,
        Guid createdByUserId) : base(id)
    {
        Title = title;
        Description = description;
        AcademicYear = academicYear;
        CreatedByUserId = createdByUserId;
        var now = DateTimeOffset.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
        Status = ImprovementPriorityStatuses.Open;
    }

    public static ImprovementPriority Open(
        string title,
        string description,
        string academicYear,
        Guid createdByUserId)
    {
        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Created-by user id is required.", nameof(createdByUserId));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        var trimmedTitle = title.Trim();
        if (trimmedTitle.Length > 200)
        {
            throw new ArgumentException("Title must be 200 characters or fewer.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Description is required.", nameof(description));
        }

        var trimmedDescription = description.Trim();
        if (trimmedDescription.Length > 2000)
        {
            throw new ArgumentException("Description must be 2000 characters or fewer.", nameof(description));
        }

        var year = NormaliseAcademicYear(academicYear);
        var priority = new ImprovementPriority(
            Guid.CreateVersion7(),
            trimmedTitle,
            trimmedDescription,
            year,
            createdByUserId);
        priority.Raise(new ImprovementPriorityOpened(priority.Id, priority.Title, priority.AcademicYear));
        return priority;
    }

    public void Close()
    {
        if (Status != ImprovementPriorityStatuses.Open)
        {
            throw new InvalidOperationException("Only an open priority can be closed.");
        }

        Status = ImprovementPriorityStatuses.Closed;
        UpdatedAt = DateTimeOffset.UtcNow;
        Raise(new ImprovementPriorityClosed(Id));
    }

    public static string NormaliseAcademicYear(string academicYear)
    {
        if (string.IsNullOrWhiteSpace(academicYear))
        {
            throw new ArgumentException("Academic year is required.", nameof(academicYear));
        }

        var trimmed = academicYear.Trim();
        if (trimmed.Length is < 7 or > 16)
        {
            throw new ArgumentException("Academic year is not recognised.", nameof(academicYear));
        }

        return trimmed;
    }
}

public static class ImprovementPriorityStatuses
{
    public const string Open = "open";
    public const string Closed = "closed";
}

public sealed record ImprovementPriorityOpened(Guid PriorityId, string Title, string AcademicYear) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record ImprovementPriorityClosed(Guid PriorityId) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
