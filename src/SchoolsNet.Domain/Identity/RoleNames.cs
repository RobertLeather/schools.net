namespace SchoolsNet.Domain.Identity;

/// <summary>
/// Built-in role name constants (school DB <c>roles</c> seed values).
/// </summary>
public static class RoleNames
{
    public const string PlatformOperator = "platform_operator";
    public const string MatLeader = "mat_leader";
    public const string Headteacher = "headteacher";
    public const string Slt = "slt";
    public const string SchoolBusinessManager = "school_business_manager";
    public const string Teacher = "teacher";
    public const string Staff = "staff";
    public const string SenCo = "sen_co";
    public const string Dsl = "dsl";
    public const string Parent = "parent";

    public static IReadOnlyList<string> All { get; } =
    [
        PlatformOperator,
        MatLeader,
        Headteacher,
        Slt,
        SchoolBusinessManager,
        Teacher,
        Staff,
        SenCo,
        Dsl,
        Parent
    ];
}
