using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Communicate;

public sealed class CommunicationRecipient : Entity
{
    public Guid MessageId { get; private set; }
    public Guid ContactId { get; private set; }
    public Guid PupilId { get; private set; }
    public string Address { get; private set; } = string.Empty;
    public string Status { get; private set; } = CommunicationRecipientStatuses.Pending;
    public string? Detail { get; private set; }

    private CommunicationRecipient()
    {
    }

    private CommunicationRecipient(
        Guid id,
        Guid messageId,
        Guid contactId,
        Guid pupilId,
        string address) : base(id)
    {
        MessageId = messageId;
        ContactId = contactId;
        PupilId = pupilId;
        Address = address;
        Status = CommunicationRecipientStatuses.Pending;
    }

    public static CommunicationRecipient Create(
        Guid messageId,
        Guid contactId,
        Guid pupilId,
        string? address)
    {
        if (messageId == Guid.Empty)
        {
            throw new ArgumentException("Message id is required.", nameof(messageId));
        }

        if (contactId == Guid.Empty)
        {
            throw new ArgumentException("Contact id is required.", nameof(contactId));
        }

        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        return new CommunicationRecipient(
            Guid.CreateVersion7(),
            messageId,
            contactId,
            pupilId,
            string.IsNullOrWhiteSpace(address) ? string.Empty : address.Trim());
    }

    public bool HasAddress => Address.Length > 0;

    public void MarkSent()
    {
        Status = CommunicationRecipientStatuses.Sent;
        Detail = null;
    }

    public void MarkSkipped(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Skip reason is required.", nameof(reason));
        }

        Status = CommunicationRecipientStatuses.Skipped;
        Detail = reason.Trim();
    }

    public void MarkFailed(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Failure reason is required.", nameof(reason));
        }

        Status = CommunicationRecipientStatuses.Failed;
        Detail = reason.Trim();
    }
}
