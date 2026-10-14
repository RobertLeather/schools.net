namespace SchoolsNet.Domain.Identity;

/// <summary>MIS chrome appearance stored on the user account (UI-12).</summary>
public static class UiThemes
{
    public const string Light = "light";
    public const string Dark = "dark";

    public static readonly IReadOnlyList<string> All = [Light, Dark];

    public static bool IsSupported(string? theme) =>
        !string.IsNullOrWhiteSpace(theme)
        && All.Contains(theme.Trim(), StringComparer.OrdinalIgnoreCase);

    public static string Normalise(string? theme)
    {
        if (string.IsNullOrWhiteSpace(theme))
        {
            return Light;
        }

        var trimmed = theme.Trim().ToLowerInvariant();
        return IsSupported(trimmed) ? trimmed : Light;
    }
}
