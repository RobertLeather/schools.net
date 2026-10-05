using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.People;

public sealed class PupilContactLink : Entity
{
    public Guid PupilId { get; private set; }
    public Guid ContactId { get; private set; }
    public string Relationship { get; private set; } = null!;
    public int Priority { get; private set; }
    public bool HasParentalResponsibility { get; private set; }

    private PupilContactLink()
    {
    }

    private PupilContactLink(
        Guid id,
        Guid pupilId,
        Guid contactId,
        string relationship,
        int priority,
        bool hasParentalResponsibility) : base(id)
    {
        PupilId = pupilId;
        ContactId = contactId;
        Relationship = relationship;
        Priority = priority;
        HasParentalResponsibility = hasParentalResponsibility;
    }

    public static PupilContactLink Create(
        Guid pupilId,
        Guid contactId,
        string relationship,
        int priority,
        bool hasParentalResponsibility)
    {
        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        if (contactId == Guid.Empty)
        {
            throw new ArgumentException("Contact id is required.", nameof(contactId));
        }

        if (string.IsNullOrWhiteSpace(relationship))
        {
            throw new ArgumentException("Relationship is required.", nameof(relationship));
        }

        if (priority < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(priority), "Priority must be at least 1.");
        }

        return new PupilContactLink(
            Guid.CreateVersion7(),
            pupilId,
            contactId,
            relationship.Trim(),
            priority,
            hasParentalResponsibility);
    }

    public void Update(string relationship, int priority, bool hasParentalResponsibility)
    {
        if (string.IsNullOrWhiteSpace(relationship))
        {
            throw new ArgumentException("Relationship is required.", nameof(relationship));
        }

        if (priority < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(priority), "Priority must be at least 1.");
        }

        Relationship = relationship.Trim();
        Priority = priority;
        HasParentalResponsibility = hasParentalResponsibility;
    }
}
