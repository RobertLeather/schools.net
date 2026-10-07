using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Safeguarding;

public sealed class SafeguardingConcern : AggregateRoot
{
    public Guid PupilId { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public string Category { get; private set; } = null!;
    public string Notes { get; private set; } = null!;
    public string Status { get; private set; } = ConcernStatuses.Open;
    public Guid RecordedByUserId { get; private set; }
    public Guid? LinkedIncidentId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private SafeguardingConcern()
    {
    }

    private SafeguardingConcern(
        Guid id,
        Guid pupilId,
        DateTimeOffset occurredAt,
        string category,
        string notes,
        Guid recordedByUserId,
        Guid? linkedIncidentId) : base(id)
    {
        PupilId = pupilId;
        OccurredAt = occurredAt;
        Category = category;
        Notes = notes;
        RecordedByUserId = recordedByUserId;
        LinkedIncidentId = linkedIncidentId;
        var now = DateTimeOffset.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public static SafeguardingConcern Record(
        Guid pupilId,
        DateTimeOffset occurredAt,
        string category,
        string notes,
        Guid recordedByUserId,
        Guid? linkedIncidentId = null)
    {
        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new ArgumentException("Category is required.", nameof(category));
        }

        if (string.IsNullOrWhiteSpace(notes))
        {
            throw new ArgumentException("Notes are required.", nameof(notes));
        }

        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        return new SafeguardingConcern(
            Guid.CreateVersion7(),
            pupilId,
            occurredAt,
            category.Trim(),
            notes.Trim(),
            recordedByUserId,
            linkedIncidentId);
    }

    public void Close()
    {
        Status = ConcernStatuses.Closed;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void LinkIncident(Guid incidentId)
    {
        if (incidentId == Guid.Empty)
        {
            throw new ArgumentException("Incident id is required.", nameof(incidentId));
        }

        LinkedIncidentId = incidentId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
