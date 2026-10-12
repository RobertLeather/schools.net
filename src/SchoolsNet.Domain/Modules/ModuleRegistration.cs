using SchoolsNet.Domain.Common;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Modules;

public sealed class ModuleRegistration : Entity
{
    public string ModuleId { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public bool IsEnabled { get; private set; }

    private ModuleRegistration()
    {
    }

    private ModuleRegistration(Guid id, string moduleId, string title, bool isEnabled) : base(id)
    {
        ModuleId = moduleId;
        Title = title;
        IsEnabled = isEnabled;
    }

    public static ModuleRegistration Create(string moduleId, string title, bool isEnabled = true)
    {
        if (string.IsNullOrWhiteSpace(moduleId))
        {
            throw new ArgumentException("Module id is required.", nameof(moduleId));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        return new ModuleRegistration(
            Guid.CreateVersion7(),
            moduleId.Trim().ToLowerInvariant(),
            title.Trim(),
            isEnabled);
    }

    public const string MisCore = "mis-core";
    public const string PortalShell = "portal-shell";
    public const string Attendance = "attendance";
    public const string Behaviour = "behaviour";
    public const string Meals = "meals";
    public const string Census = "census";
    public const string Assessments = "assessments";
    public const string Transfers = "transfers";
    public const string Reporting = "reporting";
    public const string PassTracker = "pass-tracker";
    public const string PassAnalytics = "pass-analytics";
    public const string PupilProgress = "pupil-progress";
    public const string Exams = "exams";
    public const string Communicate = "communicate";
    public const string Events = "events";
    public const string PassObserve = "pass-observe";
    public const string MatDashboards = "mat-dashboards";

    public static IReadOnlyList<ModuleRegistration> SeedBuiltIn(SchoolPhase? phase = null)
    {
        var secondary = phase is SchoolPhase.Secondary or SchoolPhase.AllThrough;
        return
        [
            Create(MisCore, "MIS Core", isEnabled: true),
            Create(PortalShell, "Portal Shell", isEnabled: true),
            Create(Attendance, "Attendance", isEnabled: true),
            Create(Behaviour, "Behaviour", isEnabled: true),
            Create(Meals, "Meals", isEnabled: true),
            Create(Census, "Census", isEnabled: true),
            Create(Assessments, "Assessments", isEnabled: true),
            Create(Transfers, "Transfers", isEnabled: true),
            Create(Reporting, "Reporting", isEnabled: true),
            Create(PassTracker, "PASS Tracker", isEnabled: true),
            Create(PassAnalytics, "PASS Analytics", isEnabled: secondary),
            Create(PupilProgress, "Pupil Progress", isEnabled: secondary),
            Create(Exams, "Exams", isEnabled: secondary),
            Create(Communicate, "Communicate", isEnabled: true),
            Create(Events, "Events", isEnabled: true),
            Create(PassObserve, "PASS Observe", isEnabled: true),
            Create(MatDashboards, "MAT dashboards", isEnabled: true)
        ];
    }

    public void Enable() => IsEnabled = true;

    public void Disable() => IsEnabled = false;
}
