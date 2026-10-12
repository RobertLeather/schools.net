using SchoolsNet.Domain.Identity;

namespace SchoolsNet.Application.Records;

/// <summary>Role gates for attendance, behaviour, meals, census, assessments, transfers, secondary modules, engagement, and SEC-08.</summary>
public static class AccessPolicies
{
    private static readonly HashSet<string> SchoolStaff = new(StringComparer.OrdinalIgnoreCase)
    {
        RoleNames.PlatformOperator,
        RoleNames.MatLeader,
        RoleNames.Headteacher,
        RoleNames.Slt,
        RoleNames.SchoolBusinessManager,
        RoleNames.Teacher,
        RoleNames.Staff,
        RoleNames.SenCo,
        RoleNames.Dsl
    };

    private static readonly HashSet<string> HistoricalAmendRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        RoleNames.PlatformOperator,
        RoleNames.Headteacher,
        RoleNames.Slt,
        RoleNames.SchoolBusinessManager
    };

    public static bool CanTakeRegister(IEnumerable<string> roles) =>
        roles.Any(r => SchoolStaff.Contains(r));

    public static bool CanAmendHistoricalAttendance(IEnumerable<string> roles) =>
        roles.Any(r => HistoricalAmendRoles.Contains(r));

    public static bool CanLogBehaviour(IEnumerable<string> roles) => CanTakeRegister(roles);

    public static bool CanSeeProtectedFields(IEnumerable<string> roles) =>
        RoleFieldFilter.CanSeeProtectedFields(roles);

    public static bool CanTakeMealRegister(IEnumerable<string> roles) => CanTakeRegister(roles);

    public static bool CanManageMealEligibility(IEnumerable<string> roles) =>
        roles.Any(r => HistoricalAmendRoles.Contains(r));

    public static bool CanWorkCensus(IEnumerable<string> roles) =>
        roles.Any(r => HistoricalAmendRoles.Contains(r));

    public static bool CanRecordAssessment(IEnumerable<string> roles) => CanTakeRegister(roles);

    public static bool CanSubmitStatutory(IEnumerable<string> roles) =>
        roles.Any(r => HistoricalAmendRoles.Contains(r));

    public static bool CanTransferPupils(IEnumerable<string> roles) =>
        roles.Any(r => HistoricalAmendRoles.Contains(r));

    public static bool CanRunReports(IEnumerable<string> roles) => CanTakeRegister(roles);

    public static bool CanRunDecisionReports(IEnumerable<string> roles) =>
        roles.Any(r =>
            string.Equals(r, RoleNames.PlatformOperator, StringComparison.OrdinalIgnoreCase)
            || string.Equals(r, RoleNames.MatLeader, StringComparison.OrdinalIgnoreCase)
            || string.Equals(r, RoleNames.Headteacher, StringComparison.OrdinalIgnoreCase)
            || string.Equals(r, RoleNames.Slt, StringComparison.OrdinalIgnoreCase));

    public static bool CanRunMatReports(IEnumerable<string> roles) =>
        roles.Any(r =>
            string.Equals(r, RoleNames.PlatformOperator, StringComparison.OrdinalIgnoreCase)
            || string.Equals(r, RoleNames.MatLeader, StringComparison.OrdinalIgnoreCase));

    public static bool CanViewTracker(IEnumerable<string> roles) => CanTakeRegister(roles);

    public static bool CanUpdateFormativeJudgements(IEnumerable<string> roles) =>
        roles.Any(r =>
            string.Equals(r, RoleNames.PlatformOperator, StringComparison.OrdinalIgnoreCase)
            || string.Equals(r, RoleNames.Headteacher, StringComparison.OrdinalIgnoreCase)
            || string.Equals(r, RoleNames.Slt, StringComparison.OrdinalIgnoreCase)
            || string.Equals(r, RoleNames.Teacher, StringComparison.OrdinalIgnoreCase)
            || string.Equals(r, RoleNames.SenCo, StringComparison.OrdinalIgnoreCase));

    public static bool CanViewSltHome(IEnumerable<string> roles) => CanRunDecisionReports(roles);

    public static bool CanViewSbmHome(IEnumerable<string> roles) =>
        roles.Any(r =>
            string.Equals(r, RoleNames.PlatformOperator, StringComparison.OrdinalIgnoreCase)
            || string.Equals(r, RoleNames.Headteacher, StringComparison.OrdinalIgnoreCase)
            || string.Equals(r, RoleNames.SchoolBusinessManager, StringComparison.OrdinalIgnoreCase));

    public static bool CanViewMatHome(IEnumerable<string> roles) => CanRunMatReports(roles);

    public static bool CanViewSecondary(IEnumerable<string> roles) => CanViewTracker(roles);

    public static bool CanRecordProgress(IEnumerable<string> roles) => CanUpdateFormativeJudgements(roles);

    public static bool CanManageAnalyticsEvidence(IEnumerable<string> roles) => CanViewSltHome(roles);

    public static bool CanViewExams(IEnumerable<string> roles) => CanViewSecondary(roles);

    public static bool CanManageExams(IEnumerable<string> roles) => CanWorkCensus(roles);

    public static bool CanViewCommunicate(IEnumerable<string> roles) => CanTakeRegister(roles);

    public static bool CanSendCommunicate(IEnumerable<string> roles) => CanWorkCensus(roles);

    public static bool CanViewEvents(IEnumerable<string> roles) => CanTakeRegister(roles);

    public static bool CanManageEvents(IEnumerable<string> roles) => CanTakeRegister(roles);

    public static bool CanViewObserve(IEnumerable<string> roles) => CanTakeRegister(roles);

    public static bool CanRecordObserve(IEnumerable<string> roles) => CanViewSltHome(roles);

    public static bool CanViewMatDashboard(IEnumerable<string> roles) => CanViewMatHome(roles);

    public static string PrimaryRoleView(IEnumerable<string> roles)
    {
        if (CanViewMatHome(roles))
        {
            return RoleViews.Mat;
        }

        if (CanViewSltHome(roles))
        {
            return RoleViews.Slt;
        }

        if (roles.Any(r => string.Equals(r, RoleNames.SchoolBusinessManager, StringComparison.OrdinalIgnoreCase)))
        {
            return RoleViews.Sbm;
        }

        if (CanTakeRegister(roles))
        {
            return RoleViews.Teacher;
        }

        return RoleViews.Staff;
    }
}

public static class RoleViews
{
    public const string Teacher = "teacher";
    public const string Sbm = "sbm";
    public const string Slt = "slt";
    public const string Mat = "mat";
    public const string Staff = "staff";
}
