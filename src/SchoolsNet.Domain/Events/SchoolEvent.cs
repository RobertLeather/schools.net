using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Events;

/// <summary>EVT-01: a club, trip, or parents’ evening with pupil assignments, consents, and attendance.</summary>
public sealed class SchoolEvent : AggregateRoot
{
    public string Title { get; private set; } = null!;
    public string EventType { get; private set; } = null!;
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset EndsAt { get; private set; }
    public string Location { get; private set; } = null!;
    public string Status { get; private set; } = SchoolEventStatuses.Scheduled;
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private readonly List<EventAssignment> _assignments = [];

    public IReadOnlyList<EventAssignment> Assignments => _assignments;

    private SchoolEvent()
    {
    }

    private SchoolEvent(
        Guid id,
        string title,
        string eventType,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        string location,
        Guid createdByUserId) : base(id)
    {
        Title = title;
        EventType = eventType;
        StartsAt = startsAt;
        EndsAt = endsAt;
        Location = location;
        CreatedByUserId = createdByUserId;
        var now = DateTimeOffset.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
        Status = SchoolEventStatuses.Scheduled;
    }

    public static SchoolEvent Create(
        string title,
        string eventType,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        string location,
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

        var normalisedType = SchoolEventTypes.Normalise(eventType);
        if (!SchoolEventTypes.IsValid(normalisedType))
        {
            throw new ArgumentException("Event type is not recognised.", nameof(eventType));
        }

        if (endsAt <= startsAt)
        {
            throw new ArgumentException("End must be after start.", nameof(endsAt));
        }

        if (string.IsNullOrWhiteSpace(location))
        {
            throw new ArgumentException("Location is required.", nameof(location));
        }

        var trimmedLocation = location.Trim();
        if (trimmedLocation.Length > 200)
        {
            throw new ArgumentException("Location must be 200 characters or fewer.", nameof(location));
        }

        var schoolEvent = new SchoolEvent(
            Guid.CreateVersion7(),
            trimmedTitle,
            normalisedType,
            startsAt,
            endsAt,
            trimmedLocation,
            createdByUserId);
        schoolEvent.Raise(new SchoolEventCreated(schoolEvent.Id, schoolEvent.EventType, schoolEvent.Title));
        return schoolEvent;
    }

    public void AssignPupils(IReadOnlyList<Guid> pupilIds)
    {
        EnsureScheduled();
        ArgumentNullException.ThrowIfNull(pupilIds);
        if (pupilIds.Count == 0)
        {
            throw new ArgumentException("At least one pupil is required.", nameof(pupilIds));
        }

        var existing = _assignments.Select(a => a.PupilId).ToHashSet();
        var added = 0;
        foreach (var pupilId in pupilIds.Distinct())
        {
            if (pupilId == Guid.Empty || !existing.Add(pupilId))
            {
                continue;
            }

            _assignments.Add(EventAssignment.Create(Id, pupilId));
            added++;
        }

        if (added == 0)
        {
            throw new ArgumentException("Those pupils are already assigned.", nameof(pupilIds));
        }

        Touch();
        Raise(new SchoolEventPupilsAssigned(Id, added));
    }

    public void RecordConsent(Guid pupilId, string consentStatus)
    {
        EnsureScheduled();
        Assignment(pupilId).RecordConsent(consentStatus);
        Touch();
    }

    public void RecordAttendance(Guid pupilId, string attendanceStatus)
    {
        EnsureScheduled();
        Assignment(pupilId).RecordAttendance(attendanceStatus);
        Touch();
    }

    public void Cancel()
    {
        EnsureScheduled();
        Status = SchoolEventStatuses.Cancelled;
        Touch();
        Raise(new SchoolEventCancelled(Id));
    }

    public void Complete()
    {
        EnsureScheduled();
        Status = SchoolEventStatuses.Completed;
        Touch();
        Raise(new SchoolEventCompleted(Id));
    }

    public void Hydrate(IEnumerable<EventAssignment> assignments)
    {
        ArgumentNullException.ThrowIfNull(assignments);
        _assignments.Clear();
        _assignments.AddRange(assignments);
    }

    private EventAssignment Assignment(Guid pupilId)
    {
        var assignment = _assignments.FirstOrDefault(a => a.PupilId == pupilId);
        if (assignment is null)
        {
            throw new ArgumentException("Pupil is not assigned to this event.", nameof(pupilId));
        }

        return assignment;
    }

    private void EnsureScheduled()
    {
        if (Status != SchoolEventStatuses.Scheduled)
        {
            throw new InvalidOperationException("Only a scheduled event can be updated.");
        }
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}

public sealed record SchoolEventCreated(Guid EventId, string EventType, string Title) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record SchoolEventPupilsAssigned(Guid EventId, int AddedCount) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record SchoolEventCancelled(Guid EventId) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record SchoolEventCompleted(Guid EventId) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
