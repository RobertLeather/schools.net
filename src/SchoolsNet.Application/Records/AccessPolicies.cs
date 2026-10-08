using SchoolsNet.Domain.Identity;

namespace SchoolsNet.Application.Records;

/// <summary>Role gates for attendance, behaviour, meals, census, assessments, transfers, and SEC-08.</summary>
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
}
