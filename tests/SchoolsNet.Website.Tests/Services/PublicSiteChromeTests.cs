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
    [InlineData("http://localhost:8081/edit", false)]
    [InlineData("http://localhost:8081/mis/pupils", false)]
    public void IsPublicHome_detects_root_only(string uri, bool expected)
    {
        Assert.Equal(expected, PublicSiteChrome.IsPublicHome(uri));
    }

    [Theory]
    [InlineData("http://localhost:8081/login", true)]
    [InlineData("http://localhost:8081/login?tenant=oak", true)]
    [InlineData("http://localhost:8081/login/oidc/complete", true)]
    [InlineData("http://localhost:8081/", false)]
    [InlineData("http://localhost:8081/mis", false)]
    public void IsLogin_covers_sign_in_routes(string uri, bool expected)
    {
        Assert.Equal(expected, PublicSiteChrome.IsLogin(uri));
    }

    [Theory]
    [InlineData("http://localhost:8081/edit", true)]
    [InlineData("http://localhost:8081/edit/home", true)]
    [InlineData("http://localhost:8081/edit?page=home", true)]
    [InlineData("http://localhost:8081/", false)]
    [InlineData("http://localhost:8081/mis", false)]
    public void IsEdit_covers_authoring_routes(string uri, bool expected)
    {
        Assert.Equal(expected, PublicSiteChrome.IsEdit(uri));
    }

    [Theory]
    [InlineData("http://localhost:8081/mis", true)]
    [InlineData("http://localhost:8081/mis/pupils", true)]
    [InlineData("http://localhost:8081/", false)]
    [InlineData("http://localhost:8081/login", false)]
    [InlineData("http://localhost:8081/edit", false)]
    public void IsMis_covers_signed_in_app_routes(string uri, bool expected)
    {
        Assert.Equal(expected, PublicSiteChrome.IsMis(uri));
    }

    [Theory]
    [InlineData("http://localhost:8081/", true)]
    [InlineData("http://localhost:8081/login", true)]
    [InlineData("http://localhost:8081/login?tenant=oak", true)]
    [InlineData("http://localhost:8081/login/oidc/complete", true)]
    [InlineData("http://localhost:8081/edit", true)]
    [InlineData("http://localhost:8081/edit/home", true)]
    [InlineData("http://localhost:8081/mis", false)]
    [InlineData("http://localhost:8081/mis/pupils", false)]
    public void HideSidebar_covers_home_login_and_edit(string uri, bool expected)
    {
        Assert.Equal(expected, PublicSiteChrome.HideSidebar(uri));
    }

    [Theory]
    [InlineData("http://localhost:8081/", "app-shell app-shell--no-nav app-shell--public")]
    [InlineData("http://localhost:8081/login", "app-shell app-shell--no-nav")]
    [InlineData("http://localhost:8081/login/oidc/complete", "app-shell app-shell--no-nav")]
    [InlineData("http://localhost:8081/edit", "app-shell app-shell--no-nav")]
    [InlineData("http://localhost:8081/mis", "app-shell app-shell--mis")]
    [InlineData("http://localhost:8081/mis/pupils", "app-shell app-shell--mis")]
    public void ShellClass_marks_public_and_mis_surfaces(string uri, string expected)
    {
        Assert.Equal(expected, PublicSiteChrome.ShellClass(uri));
    }
}
