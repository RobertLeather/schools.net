using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public sealed class WebsiteEditorChromeTests
{
    [Theory]
    [InlineData("/app/website", true)]
    [InlineData("/app/website/", true)]
    [InlineData("/APP/WEBSITE", true)]
    [InlineData("/app/website/pages", true)]
    [InlineData("/site", true)]
    [InlineData("/site/", true)]
    [InlineData("/site/welcome", true)]
    [InlineData("/app/pupils", false)]
    [InlineData("/app/website-old", false)]
    [InlineData("/sitemap", false)]
    [InlineData("", false)]
    public void Authoring_and_public_site_hide_the_mis_sidebar(string path, bool hides)
    {
        Assert.Equal(hides, WebsiteEditorChrome.HidesMisNavigation(path));
    }

    [Fact]
    public void Insert_tools_wait_for_a_row_and_welcome_cannot_be_deleted()
    {
        Assert.Equal("15% 60% 25%", WebsiteEditorChrome.GridColumns);
        Assert.False(WebsiteEditorChrome.InsertToolsEnabled(rowSelected: false));
        Assert.True(WebsiteEditorChrome.InsertToolsEnabled(rowSelected: true));
        Assert.False(WebsiteEditorChrome.CanDeletePage(isWelcome: true));
        Assert.True(WebsiteEditorChrome.CanDeletePage(isWelcome: false));
    }
}
