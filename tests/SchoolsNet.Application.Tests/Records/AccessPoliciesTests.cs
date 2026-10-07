using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Identity;

namespace SchoolsNet.Application.Tests.Records;

public sealed class AccessPoliciesTests
{
    [Fact]
    public void Teacher_can_take_register_but_not_amend_history_or_see_safeguarding()
    {
        string[] roles = [RoleNames.Teacher];

        Assert.True(AccessPolicies.CanTakeRegister(roles));
        Assert.True(AccessPolicies.CanLogBehaviour(roles));
        Assert.False(AccessPolicies.CanAmendHistoricalAttendance(roles));
        Assert.False(AccessPolicies.CanSeeProtectedFields(roles));
    }

    [Fact]
    public void Dsl_and_senco_see_protected_fields()
    {
        Assert.True(AccessPolicies.CanSeeProtectedFields([RoleNames.Dsl]));
        Assert.True(AccessPolicies.CanSeeProtectedFields([RoleNames.SenCo]));
        Assert.True(AccessPolicies.CanAmendHistoricalAttendance([RoleNames.Slt]));
    }

    [Fact]
    public void Parent_cannot_take_register()
    {
        Assert.False(AccessPolicies.CanTakeRegister([RoleNames.Parent]));
        Assert.False(AccessPolicies.CanLogBehaviour([RoleNames.Parent]));
    }
}
