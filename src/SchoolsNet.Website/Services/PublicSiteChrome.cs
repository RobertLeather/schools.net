namespace SchoolsNet.Website.Services;

/// <summary>
/// Public school homepage and sign-in chrome are header-only; MIS routes keep the sidebar.
/// </summary>
public static class PublicSiteChrome
{
    public static bool IsPublicHome(string uri) => PathIs(uri, static path => path.Length == 0);

    public static bool IsLogin(string uri) =>
        PathIs(uri, static path =>
            path.Equals("login", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("login/", StringComparison.OrdinalIgnoreCase));

    public static bool HideSidebar(string uri) => IsPublicHome(uri) || IsLogin(uri);

    private static bool PathIs(string uri, Func<string, bool> match)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        return match(parsed.AbsolutePath.Trim('/'));
    }
}
