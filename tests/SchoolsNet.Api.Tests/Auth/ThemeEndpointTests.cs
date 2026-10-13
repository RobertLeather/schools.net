using SchoolsNet.Api.Endpoints;

namespace SchoolsNet.Api.Tests.Auth;

public sealed class ThemeEndpointTests
{
    [Fact]
    public void Auth_maps_preferred_theme_update()
    {
        var source = File.ReadAllText(
            Path.Combine(RepoRoot(), "src", "SchoolsNet.Api", "Endpoints", "AuthEndpoints.cs"));

        Assert.Contains("MapPut(\"/me/theme\"", source);
        Assert.Contains("UpdatePreferredThemeHandler", source);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SchoolsNet.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not find SchoolsNet.slnx from " + AppContext.BaseDirectory);
    }
}
