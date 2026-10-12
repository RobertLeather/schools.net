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
        Assert.True(AccessPolicies.CanTakeMealRegister(roles));
        Assert.False(AccessPolicies.CanManageMealEligibility(roles));
        Assert.False(AccessPolicies.CanWorkCensus(roles));
        Assert.False(AccessPolicies.CanTransferPupils(roles));
        Assert.True(AccessPolicies.CanRecordAssessment(roles));
        Assert.True(AccessPolicies.CanViewTracker(roles));
        Assert.True(AccessPolicies.CanUpdateFormativeJudgements(roles));
        Assert.Equal(RoleViews.Teacher, AccessPolicies.PrimaryRoleView(roles));
    }

    [Fact]
    public void Dsl_and_senco_see_protected_fields()
    {
        Assert.True(AccessPolicies.CanSeeProtectedFields([RoleNames.Dsl]));
        Assert.True(AccessPolicies.CanSeeProtectedFields([RoleNames.SenCo]));
        Assert.True(AccessPolicies.CanAmendHistoricalAttendance([RoleNames.Slt]));
        Assert.True(AccessPolicies.CanWorkCensus([RoleNames.SchoolBusinessManager]));
        Assert.True(AccessPolicies.CanTransferPupils([RoleNames.Headteacher]));
        Assert.True(AccessPolicies.CanSubmitStatutory([RoleNames.Slt]));
        Assert.Equal(RoleViews.Slt, AccessPolicies.PrimaryRoleView([RoleNames.Headteacher]));
        Assert.Equal(RoleViews.Sbm, AccessPolicies.PrimaryRoleView([RoleNames.SchoolBusinessManager]));
        Assert.Equal(RoleViews.Mat, AccessPolicies.PrimaryRoleView([RoleNames.MatLeader]));
        Assert.False(AccessPolicies.CanUpdateFormativeJudgements([RoleNames.SchoolBusinessManager]));
        Assert.True(AccessPolicies.CanViewCommunicate([RoleNames.Teacher]));
        Assert.False(AccessPolicies.CanSendCommunicate([RoleNames.Teacher]));
        Assert.True(AccessPolicies.CanSendCommunicate([RoleNames.SchoolBusinessManager]));
        Assert.True(AccessPolicies.CanManageEvents([RoleNames.Teacher]));
        Assert.False(AccessPolicies.CanRecordObserve([RoleNames.Teacher]));
        Assert.True(AccessPolicies.CanRecordObserve([RoleNames.Slt]));
        Assert.True(AccessPolicies.CanViewMatDashboard([RoleNames.MatLeader]));
        Assert.False(AccessPolicies.CanViewMatDashboard([RoleNames.Teacher]));
    }

    [Fact]
    public void Parent_cannot_take_register()
    {
        Assert.False(AccessPolicies.CanTakeRegister([RoleNames.Parent]));
        Assert.False(AccessPolicies.CanLogBehaviour([RoleNames.Parent]));
    }
}
