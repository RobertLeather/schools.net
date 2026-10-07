using SchoolsNet.Domain.Common;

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

    public static IReadOnlyList<ModuleRegistration> SeedBuiltIn() =>
    [
        Create(MisCore, "MIS Core", isEnabled: true),
        Create(PortalShell, "Portal Shell", isEnabled: true),
        Create(Attendance, "Attendance", isEnabled: true),
        Create(Behaviour, "Behaviour", isEnabled: true)
    ];

    public void Enable() => IsEnabled = true;

    public void Disable() => IsEnabled = false;
}
