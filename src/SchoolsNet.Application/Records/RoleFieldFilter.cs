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
}
