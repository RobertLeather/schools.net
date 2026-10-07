using SchoolsNet.Domain.Identity;

namespace SchoolsNet.Application.Records;

/// <summary>Role gates for Phase 1 attendance, behaviour, and SEC-08 protected records.</summary>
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
}
