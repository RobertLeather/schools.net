using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Behaviour;

public sealed class BehaviourIncident : AggregateRoot
{
    public DateTimeOffset OccurredAt { get; private set; }
    public string Location { get; private set; } = null!;
    public string Category { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public string Status { get; private set; } = IncidentStatuses.Open;
    public Guid RecordedByUserId { get; private set; }
    public Guid? LinkedSafeguardingConcernId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private readonly List<BehaviourInvolvement> _involvements = [];
    private readonly List<BehaviourOutcome> _outcomes = [];

    public IReadOnlyList<BehaviourInvolvement> Involvements => _involvements;
    public IReadOnlyList<BehaviourOutcome> Outcomes => _outcomes;

    private BehaviourIncident()
    {
    }

    private BehaviourIncident(
        Guid id,
        DateTimeOffset occurredAt,
        string location,
        string category,
        string description,
        Guid recordedByUserId) : base(id)
    {
        OccurredAt = occurredAt;
        Location = location;
        Category = category;
        Description = description;
        RecordedByUserId = recordedByUserId;
        var now = DateTimeOffset.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public static BehaviourIncident Log(
        DateTimeOffset occurredAt,
        string location,
        string category,
        string description,
        Guid recordedByUserId,
        IReadOnlyList<(Guid PupilId, string Role)> involvements)
    {
        if (string.IsNullOrWhiteSpace(location))
        {
            throw new ArgumentException("Location is required.", nameof(location));
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new ArgumentException("Category is required.", nameof(category));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Description is required.", nameof(description));
        }

        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        ArgumentNullException.ThrowIfNull(involvements);
        if (involvements.Count == 0)
        {
            throw new ArgumentException("At least one pupil must be involved.", nameof(involvements));
        }

        var incident = new BehaviourIncident(
            Guid.CreateVersion7(),
            occurredAt,
            location.Trim(),
            category.Trim(),
            description.Trim(),
            recordedByUserId);

        foreach (var (pupilId, role) in involvements)
        {
            incident._involvements.Add(BehaviourInvolvement.Create(incident.Id, pupilId, role));
        }

        incident.Raise(new BehaviourIncidentLogged(incident.Id, incident.Category, incident.OccurredAt));
        return incident;
    }

    public void UpdateDetails(DateTimeOffset occurredAt, string location, string category, string description)
    {
        if (string.IsNullOrWhiteSpace(location))
        {
            throw new ArgumentException("Location is required.", nameof(location));
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new ArgumentException("Category is required.", nameof(category));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Description is required.", nameof(description));
        }

        OccurredAt = occurredAt;
        Location = location.Trim();
        Category = category.Trim();
        Description = description.Trim();
        Touch();
    }

    public BehaviourOutcome RecordOutcome(string action, Guid recordedByUserId, string? sanction = null, string? notes = null)
    {
        var outcome = BehaviourOutcome.Create(Id, action, recordedByUserId, sanction, notes);
        _outcomes.Add(outcome);
        Touch();
        return outcome;
    }

    public void Close()
    {
        Status = IncidentStatuses.Closed;
        Touch();
    }

    public void Reopen()
    {
        Status = IncidentStatuses.Open;
        Touch();
    }

    public void LinkSafeguardingConcern(Guid concernId)
    {
        if (concernId == Guid.Empty)
        {
            throw new ArgumentException("Concern id is required.", nameof(concernId));
        }

        LinkedSafeguardingConcernId = concernId;
        Touch();
    }

    public void Hydrate(IEnumerable<BehaviourInvolvement> involvements, IEnumerable<BehaviourOutcome> outcomes)
    {
        ArgumentNullException.ThrowIfNull(involvements);
        ArgumentNullException.ThrowIfNull(outcomes);
        _involvements.Clear();
        _involvements.AddRange(involvements);
        _outcomes.Clear();
        _outcomes.AddRange(outcomes);
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
