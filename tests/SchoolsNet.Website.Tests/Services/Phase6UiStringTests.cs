using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SchoolsNet.Domain.Website;
using SchoolsNet.Website;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Services;

public sealed class Phase6UiStringTests
{
    [Theory]
    [InlineData("en", "NavWebsite")]
    [InlineData("cy", "WebsiteHierarchy")]
    [InlineData("es", "WebsiteTemplates")]
    [InlineData("bg", "WebsiteToolNotice")]
    [InlineData("en", "DfeContactDetails")]
    [InlineData("cy", "DfeCurriculum")]
    [InlineData("es", "WebsiteSaved")]
    [InlineData("bg", "WebsiteEdit")]
    [InlineData("en", "WebsiteLinkAsSubPage")]
    [InlineData("cy", "DfePaperCopies")]
    [InlineData("es", "WebsiteTemplateNewspaper")]
    [InlineData("bg", "WebsiteSelectRow")]
    public void Phase6_strings_localise_for_launch_languages(string culture, string key)
    {
        var options = Options.Create(new LocalizationOptions());
        var factory = new ResourceManagerStringLocalizerFactory(options, NullLoggerFactory.Instance);
        var localizer = factory.Create(typeof(UiStrings));
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            var value = localizer[key];
            Assert.False(value.ResourceNotFound, $"Missing {key} for {culture}");
            Assert.False(string.IsNullOrWhiteSpace(value.Value));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Website_ui_keys_cover_statutory_items_templates_and_tools()
    {
        Assert.Equal("DfeContactDetails", WebsiteUi.RequirementKey(DfePublicationCatalogue.ContactDetails));
        Assert.Equal("DfePeSportPremium", WebsiteUi.RequirementKey(DfePublicationCatalogue.PeSportPremium));
        Assert.Equal("DfeCareers", WebsiteUi.RequirementKey(DfePublicationCatalogue.Careers));
        Assert.Equal("DfePaperCopies", WebsiteUi.RequirementKey(DfePublicationCatalogue.PaperCopies));
        Assert.Equal("WebsiteTemplateSingle", WebsiteUi.TemplateKey(WebsiteTemplates.Single));
        Assert.Equal("WebsiteTemplate5050", WebsiteUi.TemplateKey(WebsiteTemplates.Split50));
        Assert.Equal("WebsiteTemplate2575", WebsiteUi.TemplateKey(WebsiteTemplates.Split25_75));
        Assert.Equal("WebsiteTemplate7525", WebsiteUi.TemplateKey(WebsiteTemplates.Split75_25));
        Assert.Equal("WebsiteTemplateNewspaper", WebsiteUi.TemplateKey(WebsiteTemplates.Newspaper));
        Assert.Equal("WebsiteToolText", WebsiteUi.ToolKey(WebsiteBlockTypes.Text));
        Assert.Equal("WebsiteToolImage", WebsiteUi.ToolKey(WebsiteBlockTypes.Image));
        Assert.Equal("WebsiteToolTable", WebsiteUi.ToolKey(WebsiteBlockTypes.Table));
        Assert.Equal("WebsiteToolCalendar", WebsiteUi.ToolKey(WebsiteBlockTypes.Calendar));
        Assert.Equal("WebsiteToolEvent", WebsiteUi.ToolKey(WebsiteBlockTypes.Event));
        Assert.Equal("WebsiteToolPageLink", WebsiteUi.ToolKey(WebsiteBlockTypes.PageLink));
        Assert.Equal("WebsiteToolRule", WebsiteUi.ToolKey(WebsiteBlockTypes.HorizontalRule));
        Assert.Equal("WebsiteToolNotice", WebsiteUi.ToolKey(WebsiteBlockTypes.ParentNotice));
    }
}
