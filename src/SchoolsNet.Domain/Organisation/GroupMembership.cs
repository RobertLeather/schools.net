using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Organisation;

public sealed class GroupMembership : Entity
{
    public Guid TeachingGroupId { get; private set; }
    public Guid PupilId { get; private set; }
    public DateTimeOffset JoinedAt { get; private set; }

    private GroupMembership()
    {
    }

    private GroupMembership(Guid id, Guid teachingGroupId, Guid pupilId) : base(id)
    {
        TeachingGroupId = teachingGroupId;
        PupilId = pupilId;
        JoinedAt = DateTimeOffset.UtcNow;
    }

    public static GroupMembership Create(Guid teachingGroupId, Guid pupilId)
    {
        if (teachingGroupId == Guid.Empty)
        {
            throw new ArgumentException("Teaching group id is required.", nameof(teachingGroupId));
        }

        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        return new GroupMembership(Guid.CreateVersion7(), teachingGroupId, pupilId);
    }
}
