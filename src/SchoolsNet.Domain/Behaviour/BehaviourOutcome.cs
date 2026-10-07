using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Behaviour;

public sealed class BehaviourOutcome : Entity
{
    public Guid IncidentId { get; private set; }
    public string Action { get; private set; } = null!;
    public string? Sanction { get; private set; }
    public string? Notes { get; private set; }
    public Guid RecordedByUserId { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }

    private BehaviourOutcome()
    {
    }

    private BehaviourOutcome(
        Guid id,
        Guid incidentId,
        string action,
        string? sanction,
        string? notes,
        Guid recordedByUserId) : base(id)
    {
        IncidentId = incidentId;
        Action = action;
        Sanction = sanction;
        Notes = notes;
        RecordedByUserId = recordedByUserId;
        RecordedAt = DateTimeOffset.UtcNow;
    }

    public static BehaviourOutcome Create(
        Guid incidentId,
        string action,
        Guid recordedByUserId,
        string? sanction = null,
        string? notes = null)
    {
        if (incidentId == Guid.Empty)
        {
            throw new ArgumentException("Incident id is required.", nameof(incidentId));
        }

        if (string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("Action is required.", nameof(action));
        }

        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        return new BehaviourOutcome(
            Guid.CreateVersion7(),
            incidentId,
            action.Trim(),
            string.IsNullOrWhiteSpace(sanction) ? null : sanction.Trim(),
            string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            recordedByUserId);
    }
}
