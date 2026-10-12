using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Communicate;

/// <summary>COM-02: a named MIS custom list of pupils used as a Communicate audience.</summary>
public sealed class CustomRecipientList : AggregateRoot
{
    public string Name { get; private set; } = null!;
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private readonly List<CustomRecipientMember> _members = [];

    public IReadOnlyList<CustomRecipientMember> Members => _members;

    public IReadOnlyList<Guid> PupilIds => _members.Select(m => m.PupilId).ToList();

    private CustomRecipientList()
    {
    }

    private CustomRecipientList(Guid id, string name, Guid createdByUserId) : base(id)
    {
        Name = name;
        CreatedByUserId = createdByUserId;
        var now = DateTimeOffset.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public static CustomRecipientList Create(string name, IReadOnlyList<Guid> pupilIds, Guid createdByUserId)
    {
        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Created-by user id is required.", nameof(createdByUserId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name is required.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > 120)
        {
            throw new ArgumentException("Name must be 120 characters or fewer.", nameof(name));
        }

        var list = new CustomRecipientList(Guid.CreateVersion7(), trimmed, createdByUserId);
        list.ReplaceMembers(pupilIds);
        list.Raise(new CustomRecipientListCreated(list.Id, list.Name));
        return list;
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name is required.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > 120)
        {
            throw new ArgumentException("Name must be 120 characters or fewer.", nameof(name));
        }

        Name = trimmed;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ReplaceMembers(IReadOnlyList<Guid> pupilIds)
    {
        ArgumentNullException.ThrowIfNull(pupilIds);
        if (pupilIds.Count == 0)
        {
            throw new ArgumentException("At least one pupil is required.", nameof(pupilIds));
        }

        _members.Clear();
        foreach (var pupilId in pupilIds.Distinct())
        {
            _members.Add(CustomRecipientMember.Create(Id, pupilId));
        }

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Hydrate(IEnumerable<CustomRecipientMember> members)
    {
        ArgumentNullException.ThrowIfNull(members);
        _members.Clear();
        _members.AddRange(members);
    }
}

public sealed class CustomRecipientMember : Entity
{
    public Guid ListId { get; private set; }
    public Guid PupilId { get; private set; }

    private CustomRecipientMember()
    {
    }

    private CustomRecipientMember(Guid id, Guid listId, Guid pupilId) : base(id)
    {
        ListId = listId;
        PupilId = pupilId;
    }

    public static CustomRecipientMember Create(Guid listId, Guid pupilId)
    {
        if (listId == Guid.Empty)
        {
            throw new ArgumentException("List id is required.", nameof(listId));
        }

        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        return new CustomRecipientMember(Guid.CreateVersion7(), listId, pupilId);
    }
}

public sealed record CustomRecipientListCreated(Guid ListId, string Name) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
