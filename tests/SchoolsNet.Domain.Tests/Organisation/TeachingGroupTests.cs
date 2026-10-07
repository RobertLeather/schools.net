using SchoolsNet.Domain.Organisation;

namespace SchoolsNet.Domain.Tests.Organisation;

public sealed class TeachingGroupTests
{
    [Fact]
    public void Create_normalises_fields_and_adds_member()
    {
        var group = TeachingGroup.Create(" Class 3A ", " 3A ", GroupTypes.Registration, " Y3 ");

        Assert.Equal("Class 3A", group.Name);
        Assert.Equal("3A", group.Code);
        Assert.Equal("Y3", group.YearGroup);
        Assert.Equal(GroupTypes.Registration, group.GroupType);
        Assert.Single(group.DomainEvents.OfType<TeachingGroupCreated>());

        var pupilId = Guid.CreateVersion7();
        var membership = group.AddMember(pupilId);
        Assert.Equal(group.Id, membership.TeachingGroupId);
        Assert.Equal(pupilId, membership.PupilId);
    }

    [Fact]
    public void Create_rejects_unknown_group_type()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            TeachingGroup.Create("3A", "3A", "house"));

        Assert.Equal("groupType", ex.ParamName);
    }
}
