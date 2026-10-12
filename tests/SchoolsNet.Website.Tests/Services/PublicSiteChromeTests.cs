using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public sealed class PublicSiteChromeTests
{
    [Theory]
    [InlineData("http://localhost:8081/", true)]
    [InlineData("http://localhost:8081", true)]
    [InlineData("https://oak.schools.net.example/", true)]
    [InlineData("http://localhost:8081/mis", false)]
    [InlineData("http://localhost:8081/login", false)]
    [InlineData("http://localhost:8081/mis/pupils", false)]
    public void IsPublicHome_detects_root_only(string uri, bool expected)
    {
        Assert.Equal(expected, PublicSiteChrome.IsPublicHome(uri));
    }

    [Theory]
    [InlineData("http://localhost:8081/", true)]
    [InlineData("http://localhost:8081/login", true)]
    [InlineData("http://localhost:8081/login?tenant=oak", true)]
    [InlineData("http://localhost:8081/login/oidc/complete", true)]
    [InlineData("http://localhost:8081/mis", false)]
    [InlineData("http://localhost:8081/mis/pupils", false)]
    public void HideSidebar_covers_home_and_login(string uri, bool expected)
    {
        Assert.Equal(expected, PublicSiteChrome.HideSidebar(uri));
    }
}
