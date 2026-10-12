using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Communicate;

/// <summary>COM-01: a hub message sent by email or SMS to an MIS-tied audience.</summary>
public sealed class CommunicationMessage : AggregateRoot
{
    public string Channel { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public string AudienceType { get; private set; } = null!;
    public string AudienceKey { get; private set; } = null!;
    public string Status { get; private set; } = CommunicationStatuses.Draft;
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }

    private readonly List<CommunicationRecipient> _recipients = [];

    public IReadOnlyList<CommunicationRecipient> Recipients => _recipients;

    private CommunicationMessage()
    {
    }

    private CommunicationMessage(
        Guid id,
        string channel,
        string subject,
        string body,
        string audienceType,
        string audienceKey,
        Guid createdByUserId) : base(id)
    {
        Channel = channel;
        Subject = subject;
        Body = body;
        AudienceType = audienceType;
        AudienceKey = audienceKey;
        CreatedByUserId = createdByUserId;
        CreatedAt = DateTimeOffset.UtcNow;
        Status = CommunicationStatuses.Draft;
    }

    public static CommunicationMessage Draft(
        string channel,
        string subject,
        string body,
        string audienceType,
        string audienceKey,
        Guid createdByUserId)
    {
        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Created-by user id is required.", nameof(createdByUserId));
        }

        var normalisedChannel = CommunicationChannels.Normalise(channel);
        if (!CommunicationChannels.IsValid(normalisedChannel))
        {
            throw new ArgumentException("Channel is not recognised.", nameof(channel));
        }

        var normalisedAudience = CommunicationAudienceTypes.Normalise(audienceType);
        if (!CommunicationAudienceTypes.IsValid(normalisedAudience))
        {
            throw new ArgumentException("Audience type is not recognised.", nameof(audienceType));
        }

        if (string.IsNullOrWhiteSpace(audienceKey))
        {
            throw new ArgumentException("Audience key is required.", nameof(audienceKey));
        }

        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new ArgumentException("Subject is required.", nameof(subject));
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            throw new ArgumentException("Body is required.", nameof(body));
        }

        var trimmedSubject = subject.Trim();
        if (trimmedSubject.Length > 200)
        {
            throw new ArgumentException("Subject must be 200 characters or fewer.", nameof(subject));
        }

        var trimmedBody = body.Trim();
        if (trimmedBody.Length > 4000)
        {
            throw new ArgumentException("Body must be 4000 characters or fewer.", nameof(body));
        }

        var message = new CommunicationMessage(
            Guid.CreateVersion7(),
            normalisedChannel,
            trimmedSubject,
            trimmedBody,
            normalisedAudience,
            audienceKey.Trim(),
            createdByUserId);
        message.Raise(new CommunicationDrafted(message.Id, message.Channel, message.AudienceType));
        return message;
    }

    public void Queue(IReadOnlyList<CommunicationRecipientDraft> recipients)
    {
        if (Status is not CommunicationStatuses.Draft and not CommunicationStatuses.Failed)
        {
            throw new InvalidOperationException("Only a draft or failed message can be queued.");
        }

        ArgumentNullException.ThrowIfNull(recipients);
        if (recipients.Count == 0)
        {
            throw new ArgumentException("At least one recipient is required.", nameof(recipients));
        }

        var unique = new HashSet<(Guid ContactId, Guid PupilId)>();
        _recipients.Clear();
        foreach (var draft in recipients)
        {
            if (!unique.Add((draft.ContactId, draft.PupilId)))
            {
                continue;
            }

            _recipients.Add(CommunicationRecipient.Create(Id, draft.ContactId, draft.PupilId, draft.Address));
        }

        if (_recipients.Count == 0)
        {
            throw new ArgumentException("At least one recipient is required.", nameof(recipients));
        }

        Status = CommunicationStatuses.Queued;
        SentAt = null;
        Raise(new CommunicationQueued(Id, _recipients.Count));
    }

    public void MarkRecipientSent(Guid recipientId)
    {
        EnsureQueued();
        Recipient(recipientId).MarkSent();
    }

    public void MarkRecipientSkipped(Guid recipientId, string reason)
    {
        EnsureQueued();
        Recipient(recipientId).MarkSkipped(reason);
    }

    public void MarkRecipientFailed(Guid recipientId, string reason)
    {
        EnsureQueued();
        Recipient(recipientId).MarkFailed(reason);
    }

    public void CompleteDispatch()
    {
        EnsureQueued();
        if (_recipients.Any(r => r.Status == CommunicationRecipientStatuses.Pending))
        {
            throw new InvalidOperationException("Pending recipients remain.");
        }

        if (_recipients.Any(r => r.Status == CommunicationRecipientStatuses.Failed))
        {
            Status = CommunicationStatuses.Failed;
            Raise(new CommunicationFailed(Id));
            return;
        }

        Status = CommunicationStatuses.Sent;
        SentAt = DateTimeOffset.UtcNow;
        Raise(new CommunicationSent(Id, _recipients.Count(r => r.Status == CommunicationRecipientStatuses.Sent)));
    }

    public void Hydrate(IEnumerable<CommunicationRecipient> recipients)
    {
        ArgumentNullException.ThrowIfNull(recipients);
        _recipients.Clear();
        _recipients.AddRange(recipients);
    }

    private CommunicationRecipient Recipient(Guid recipientId)
    {
        var recipient = _recipients.FirstOrDefault(r => r.Id == recipientId);
        if (recipient is null)
        {
            throw new ArgumentException("Recipient was not found.", nameof(recipientId));
        }

        return recipient;
    }

    private void EnsureQueued()
    {
        if (Status != CommunicationStatuses.Queued)
        {
            throw new InvalidOperationException("Only a queued message can be dispatched.");
        }
    }
}

public sealed record CommunicationRecipientDraft(Guid ContactId, Guid PupilId, string? Address);

public sealed record CommunicationDrafted(Guid MessageId, string Channel, string AudienceType) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record CommunicationQueued(Guid MessageId, int RecipientCount) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record CommunicationSent(Guid MessageId, int SentCount) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record CommunicationFailed(Guid MessageId) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
