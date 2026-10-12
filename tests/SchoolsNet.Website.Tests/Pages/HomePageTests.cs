using Bunit;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;
using SchoolsNet.Website.Components.Pages;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Pages;

public sealed class HomePageTests : BunitContext
{
    public HomePageTests()
    {
        Services.AddLocalization();
        Services.AddSingleton<SessionState>();
        Services.AddSingleton<IHttpContextAccessor>(_ => new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext()
        });
        Services.AddSingleton<LanguageService>();
        Services.AddFluentUIComponents();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void Home_renders_demo_school_and_filters_news()
    {
        var cut = Render<Home>();

        Assert.Contains("Demo school", cut.Markup);
        Assert.Contains("school-hero", cut.Markup);
        Assert.Equal(4, cut.FindAll(".school-card").Count);

        cut.Find(".school-notice__dismiss").Click();
        Assert.Empty(cut.FindAll(".school-notice"));

        cut.FindAll(".school-filter").First(b => b.TextContent.Contains("Letters", StringComparison.Ordinal)).Click();
        Assert.Single(cut.FindAll(".school-card"));

        cut.FindAll(".school-filter").First(b => b.TextContent.Contains("Celebrations", StringComparison.Ordinal)).Click();
        Assert.Single(cut.FindAll(".school-card"));

        cut.FindAll(".school-filter").First(b => b.TextContent.Contains("All", StringComparison.Ordinal)).Click();
        Assert.Equal(4, cut.FindAll(".school-card").Count);
    }
}
