using SchoolsNet.Domain.Identity;

namespace SchoolsNet.Domain.Reporting;

/// <summary>Catalog entry for a standard MIS report (RPT-01, RPT-02, RPT-04).</summary>
public sealed class ReportDefinition
{
    public string Id { get; }
    public string Title { get; }
    public string Category { get; }
    public IReadOnlyList<string> AllowedRoles { get; }
    public bool MayIncludeSensitiveFields { get; }
    public bool IsMatAggregate { get; }

    public ReportDefinition(
        string id,
        string title,
        string category,
        IReadOnlyList<string> allowedRoles,
        bool mayIncludeSensitiveFields,
        bool isMatAggregate)
    {
        Id = ReportIds.Normalise(id);
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        Title = title.Trim();
        Category = ReportCategories.Normalise(category);
        ArgumentNullException.ThrowIfNull(allowedRoles);
        if (allowedRoles.Count == 0)
        {
            throw new ArgumentException("At least one role is required.", nameof(allowedRoles));
        }

        AllowedRoles = allowedRoles;
        MayIncludeSensitiveFields = mayIncludeSensitiveFields;
        IsMatAggregate = isMatAggregate;
    }

    public bool IsAllowedFor(IEnumerable<string> roles)
    {
        ArgumentNullException.ThrowIfNull(roles);
        var roleSet = new HashSet<string>(roles, StringComparer.OrdinalIgnoreCase);
        return AllowedRoles.Any(roleSet.Contains);
    }
}

/// <summary>Built-in operational and decision reports.</summary>
public static class ReportCatalog
{
    private static readonly IReadOnlyList<string> SchoolStaff =
    [
        RoleNames.PlatformOperator,
        RoleNames.MatLeader,
        RoleNames.Headteacher,
        RoleNames.Slt,
        RoleNames.SchoolBusinessManager,
        RoleNames.Teacher,
        RoleNames.Staff,
        RoleNames.SenCo,
        RoleNames.Dsl
    ];

    private static readonly IReadOnlyList<string> CensusRoles =
    [
        RoleNames.PlatformOperator,
        RoleNames.MatLeader,
        RoleNames.Headteacher,
        RoleNames.Slt,
        RoleNames.SchoolBusinessManager
    ];

    private static readonly IReadOnlyList<string> DecisionRoles =
    [
        RoleNames.PlatformOperator,
        RoleNames.MatLeader,
        RoleNames.Headteacher,
        RoleNames.Slt
    ];

    private static readonly IReadOnlyList<string> MatRoles =
    [
        RoleNames.PlatformOperator,
        RoleNames.MatLeader
    ];

    public static IReadOnlyList<ReportDefinition> All { get; } =
    [
        new(
            ReportIds.Attendance,
            "Attendance report",
            ReportCategories.Operational,
            SchoolStaff,
            mayIncludeSensitiveFields: false,
            isMatAggregate: false),
        new(
            ReportIds.Behaviour,
            "Behaviour report",
            ReportCategories.Operational,
            SchoolStaff,
            mayIncludeSensitiveFields: true,
            isMatAggregate: false),
        new(
            ReportIds.Meals,
            "Meals report",
            ReportCategories.Operational,
            SchoolStaff,
            mayIncludeSensitiveFields: false,
            isMatAggregate: false),
        new(
            ReportIds.CensusReadiness,
            "Census readiness",
            ReportCategories.Operational,
            CensusRoles,
            mayIncludeSensitiveFields: false,
            isMatAggregate: false),
        new(
            ReportIds.SltSummary,
            "SLT summary",
            ReportCategories.Decision,
            DecisionRoles,
            mayIncludeSensitiveFields: true,
            isMatAggregate: false),
        new(
            ReportIds.MatSummary,
            "MAT summary",
            ReportCategories.Decision,
            MatRoles,
            mayIncludeSensitiveFields: false,
            isMatAggregate: true)
    ];

    public static ReportDefinition? Get(string reportId)
    {
        if (string.IsNullOrWhiteSpace(reportId))
        {
            return null;
        }

        var id = reportId.Trim().ToLowerInvariant();
        return All.FirstOrDefault(r => r.Id == id);
    }

    public static IReadOnlyList<ReportDefinition> ForRoles(IEnumerable<string> roles) =>
        All.Where(r => r.IsAllowedFor(roles)).ToList();
}
