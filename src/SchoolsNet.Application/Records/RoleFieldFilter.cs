using SchoolsNet.Application.People;
using SchoolsNet.Domain.Identity;

namespace SchoolsNet.Application.Records;

/// <summary>
/// REC-04: which pupil fields are visible for the caller's roles.
/// Teacher sees teaching-relevant fields; SBM/admin sees admin fields;
/// DSL/SENCO see protected fields when authorised.
/// </summary>
public static class RoleFieldFilter
{
    public static readonly IReadOnlySet<string> TeachingFields = new HashSet<string>(StringComparer.Ordinal)
    {
        "Id",
        "GivenName",
        "FamilyName",
        "PreferredName",
        "DateOfBirth",
        "YearId",
        "YearGroup",
        "RegistrationGroup",
        "Status"
    };

    public static readonly IReadOnlySet<string> AdminFields = new HashSet<string>(
        TeachingFields.Concat(["Upn"]),
        StringComparer.Ordinal);

    public static readonly IReadOnlySet<string> ProtectedFields = new HashSet<string>(StringComparer.Ordinal)
    {
        "SendFlags",
        "SafeguardingNotes"
    };

    private static readonly HashSet<string> AdminRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        RoleNames.PlatformOperator,
        RoleNames.MatLeader,
        RoleNames.Headteacher,
        RoleNames.Slt,
        RoleNames.SchoolBusinessManager
    };

    private static readonly HashSet<string> ProtectedRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        RoleNames.Dsl,
        RoleNames.SenCo,
        RoleNames.Headteacher,
        RoleNames.Slt,
        RoleNames.PlatformOperator
    };

    public static IReadOnlySet<string> GetVisiblePupilFields(IEnumerable<string> roles)
    {
        var roleList = roles as ICollection<string> ?? roles.ToList();
        var visible = new HashSet<string>(TeachingFields, StringComparer.Ordinal);

        if (roleList.Any(r => AdminRoles.Contains(r)))
        {
            visible.UnionWith(AdminFields);
        }

        if (roleList.Any(r => ProtectedRoles.Contains(r)))
        {
            visible.UnionWith(AdminFields);
            visible.UnionWith(ProtectedFields);
        }

        return visible;
    }

    public static bool CanSeeAdminFields(IEnumerable<string> roles) =>
        roles.Any(r => AdminRoles.Contains(r) || ProtectedRoles.Contains(r));

    public static bool CanSeeProtectedFields(IEnumerable<string> roles) =>
        roles.Any(r => ProtectedRoles.Contains(r));

    public static bool IsSchoolAdmin(IEnumerable<string> roles)
    {
        var roleList = roles as ICollection<string> ?? roles.ToList();
        return roleList.Any(r => AdminRoles.Contains(r));
    }

    public static PupilDto FilterPupil(PupilDto dto, IEnumerable<string> roles)
    {
        var visible = GetVisiblePupilFields(roles);
        return dto with
        {
            PreferredName = visible.Contains("PreferredName") ? dto.PreferredName : null,
            DateOfBirth = visible.Contains("DateOfBirth") ? dto.DateOfBirth : null,
            Upn = visible.Contains("Upn") ? dto.Upn : null,
            YearId = visible.Contains("YearId") ? dto.YearId : null,
            YearGroup = visible.Contains("YearGroup") ? dto.YearGroup : null,
            RegistrationGroup = visible.Contains("RegistrationGroup") ? dto.RegistrationGroup : null,
            SendFlags = visible.Contains("SendFlags") ? dto.SendFlags : null,
            SafeguardingNotes = visible.Contains("SafeguardingNotes") ? dto.SafeguardingNotes : null
        };
    }
}
