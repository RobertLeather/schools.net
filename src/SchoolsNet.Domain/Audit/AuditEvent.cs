using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Audit;

/// <summary>
/// Append-only audit record (not an aggregate root). Persist via <c>IAuditWriter</c>.
/// </summary>
public sealed class AuditEvent : Entity
{
    public Guid? ActorUserId { get; private set; }
    public string? ActorEmail { get; private set; }
    public string Action { get; private set; } = null!;
    public string EntityType { get; private set; } = null!;
    public Guid? EntityId { get; private set; }
    public string Summary { get; private set; } = null!;
    public DateTimeOffset OccurredAt { get; private set; }
    public string? MetadataJson { get; private set; }

    private AuditEvent()
    {
    }

    private AuditEvent(
        Guid id,
        Guid? actorUserId,
        string? actorEmail,
        string action,
        string entityType,
        Guid? entityId,
        string summary,
        string? metadataJson) : base(id)
    {
        ActorUserId = actorUserId;
        ActorEmail = actorEmail;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        Summary = summary;
        MetadataJson = metadataJson;
        OccurredAt = DateTimeOffset.UtcNow;
    }

    public static AuditEvent Create(
        string action,
        string entityType,
        string summary,
        Guid? actorUserId = null,
        string? actorEmail = null,
        Guid? entityId = null,
        string? metadataJson = null)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("Action is required.", nameof(action));
        }

        if (string.IsNullOrWhiteSpace(entityType))
        {
            throw new ArgumentException("Entity type is required.", nameof(entityType));
        }

        if (string.IsNullOrWhiteSpace(summary))
        {
            throw new ArgumentException("Summary is required.", nameof(summary));
        }

        return new AuditEvent(
            Guid.CreateVersion7(),
            actorUserId,
            string.IsNullOrWhiteSpace(actorEmail) ? null : actorEmail.Trim().ToLowerInvariant(),
            action.Trim(),
            entityType.Trim(),
            entityId,
            summary.Trim(),
            string.IsNullOrWhiteSpace(metadataJson) ? null : metadataJson);
    }
}
