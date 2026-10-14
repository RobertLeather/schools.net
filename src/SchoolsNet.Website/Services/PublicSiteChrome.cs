namespace SchoolsNet.Website.Services;

/// <summary>
/// Public school homepage, sign-in, and /edit chrome are header-only; MIS routes keep the sidebar.
/// Public and MIS share brand and type; CSS gives them distinct content width and density (UI-06).
/// </summary>
public static class PublicSiteChrome
{
    public static bool IsPublicHome(string uri) => PathIs(uri, static path => path.Length == 0);

    public static bool IsLogin(string uri) =>
        PathIs(uri, static path =>
            path.Equals("login", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("login/", StringComparison.OrdinalIgnoreCase));

    public static bool IsEdit(string uri) =>
        PathIs(uri, static path =>
            path.Equals("edit", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("edit/", StringComparison.OrdinalIgnoreCase));

    public static bool IsMis(string uri) =>
        PathIs(uri, static path =>
            path.Equals("mis", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("mis/", StringComparison.OrdinalIgnoreCase));

    public static bool HideSidebar(string uri) => IsPublicHome(uri) || IsLogin(uri) || IsEdit(uri);

    public static string ShellClass(string uri)
    {
        var classes = "app-shell";
        if (HideSidebar(uri))
        {
            classes += " app-shell--no-nav";
        }

        if (IsPublicHome(uri))
        {
            classes += " app-shell--public";
        }
        else if (IsMis(uri))
        {
            classes += " app-shell--mis";
        }

        return classes;
    }

    private static bool PathIs(string uri, Func<string, bool> match)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        return match(parsed.AbsolutePath.Trim('/'));
    }
}
