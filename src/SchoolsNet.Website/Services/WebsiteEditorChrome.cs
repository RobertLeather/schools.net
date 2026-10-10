namespace SchoolsNet.Website.Services;

/// <summary>WEB-03 layout rules shared by the authoring page and its tests.</summary>
public static class WebsiteEditorChrome
{
    public const string GridColumns = "15% 60% 25%";

    public static bool HidesMisNavigation(string absolutePath)
    {
        if (string.IsNullOrWhiteSpace(absolutePath))
        {
            return false;
        }

        var path = absolutePath.TrimEnd('/');
        return path.Equals("/app/website", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/app/website/", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/site", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/site/", StringComparison.OrdinalIgnoreCase);
    }

    public static bool InsertToolsEnabled(bool rowSelected) => rowSelected;

    public static bool CanDeletePage(bool isWelcome) => !isWelcome;
}
