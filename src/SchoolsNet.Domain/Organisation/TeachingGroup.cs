using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Organisation;

public sealed class TeachingGroup : AggregateRoot
{
    public string Name { get; private set; } = null!;
    public string Code { get; private set; } = null!;
    public string? YearGroup { get; private set; }
    public string GroupType { get; private set; } = GroupTypes.Registration;
    public DateTimeOffset CreatedAt { get; private set; }

    private TeachingGroup()
    {
    }

    private TeachingGroup(
        Guid id,
        string name,
        string code,
        string? yearGroup,
        string groupType) : base(id)
    {
        Name = name;
        Code = code;
        YearGroup = yearGroup;
        GroupType = groupType;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static TeachingGroup Create(string name, string code, string groupType, string? yearGroup = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name is required.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Code is required.", nameof(code));
        }

        if (string.IsNullOrWhiteSpace(groupType) || !GroupTypes.IsValid(groupType.Trim()))
        {
            throw new ArgumentException("Group type is not recognised.", nameof(groupType));
        }

        var group = new TeachingGroup(
            Guid.CreateVersion7(),
            name.Trim(),
            code.Trim(),
            string.IsNullOrWhiteSpace(yearGroup) ? null : yearGroup.Trim(),
            groupType.Trim().ToLowerInvariant());

        group.Raise(new TeachingGroupCreated(group.Id, group.Name, group.GroupType));
        return group;
    }

    public void Rename(string name, string code, string? yearGroup)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name is required.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Code is required.", nameof(code));
        }

        Name = name.Trim();
        Code = code.Trim();
        YearGroup = string.IsNullOrWhiteSpace(yearGroup) ? null : yearGroup.Trim();
    }

    public GroupMembership AddMember(Guid pupilId) => GroupMembership.Create(Id, pupilId);
}
