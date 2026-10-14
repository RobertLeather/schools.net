using System.Net;
using System.Net.Http;
using System.Text;
using Bunit;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SchoolsNet.Website.Components.Pages;
using SchoolsNet.Website.Components.Shared;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Pages;

/// <summary>UI-11 / TEST-03: Bootstrap layout helpers and Fluent UI removal.</summary>
public sealed class Phase7LayoutTests : BunitContext
{
    public Phase7LayoutTests()
    {
        Services.AddLocalization();
        Services.AddSingleton<SessionState>();
        Services.AddSingleton<IHttpContextAccessor>(_ => new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext()
        });
        Services.AddSingleton<LanguageService>();
        Services.AddSingleton<ThemeService>();
        Services.AddSingleton(sp => new ApiClient(
            new HttpClient(new SettingsApiHandler()) { BaseAddress = new Uri("http://localhost:8080/") },
            sp.GetRequiredService<SessionState>()));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void PageFrame_renders_title_back_link_and_content()
    {
        var cut = Render<PageFrame>(ps => ps
            .Add(p => p.Title, "Pupils")
            .Add(p => p.BackHref, "/mis/pupils")
            .Add(p => p.BackText, "Back to list")
            .Add(p => p.ChildContent, builder => builder.AddMarkupContent(0, "<p>Body</p>")));

        Assert.Contains("page-frame", cut.Markup);
        Assert.Equal("Pupils", cut.Find("h1").TextContent);
        var back = cut.Find("a.link-back");
        Assert.Equal("/mis/pupils", back.GetAttribute("href"));
        Assert.Contains("Back to list", back.TextContent);
        Assert.Contains("Body", cut.Markup);
    }

    [Fact]
    public void FormField_renders_visible_label_and_named_input()
    {
        var cut = Render<FormField>(ps => ps
            .Add(p => p.Label, "Email")
            .Add(p => p.Name, "email")
            .Add(p => p.Type, "email")
            .Add(p => p.Required, true)
            .Add(p => p.Value, "a@b.test"));

        var input = cut.Find("input#email");
        Assert.Equal("email", input.GetAttribute("type"));
        Assert.Equal("email", input.GetAttribute("name"));
        Assert.NotNull(input.GetAttribute("required"));
        Assert.Equal("Email", cut.Find("label[for=email]").TextContent);
    }

    [Fact]
    public void SignInPrompt_uses_bootstrap_alert_and_button()
    {
        var cut = Render<SignInPrompt>(ps => ps.Add(p => p.Href, "/login?tenant=oak"));

        Assert.Contains("alert-warning", cut.Markup);
        var link = cut.Find("a.btn-primary");
        Assert.Equal("/login?tenant=oak", link.GetAttribute("href"));
    }

    [Fact]
    public void MetricCard_renders_label_and_value()
    {
        var cut = Render<MetricCard>(ps => ps
            .Add(p => p.Label, "Open incidents")
            .Add(p => p.Value, "4"));

        Assert.Contains("metric-card", cut.Markup);
        Assert.Contains("Open incidents", cut.Markup);
        Assert.Contains("4", cut.Markup);
    }

    [Fact]
    public void Home_uses_bootstrap_icons_not_fluent()
    {
        var cut = Render<Home>();
        Assert.Contains("bi-envelope", cut.Markup);
        Assert.DoesNotContain("fluent", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Website_loads_bootstrap_from_cdnjs_and_has_no_fluent_package()
    {
        var root = RepoRoot();
        var appRazor = File.ReadAllText(Path.Combine(root, "src", "SchoolsNet.Website", "Components", "App.razor"));
        var csproj = File.ReadAllText(Path.Combine(root, "src", "SchoolsNet.Website", "SchoolsNet.Website.csproj"));
        var program = File.ReadAllText(Path.Combine(root, "src", "SchoolsNet.Website", "Program.cs"));

        Assert.Contains("cdnjs.cloudflare.com/ajax/libs/bootstrap/5.3.8", appRazor);
        Assert.Contains("cdnjs.cloudflare.com/ajax/libs/bootstrap-icons/1.13.1", appRazor);
        Assert.DoesNotContain("FluentUI", csproj, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("AddFluentUIComponents", program);
        Assert.DoesNotContain("Microsoft.FluentUI", program);
        Assert.Contains("data-bs-theme=\"@ThemeService.Current\"", appRazor);
    }

    [Fact]
    public void Settings_puts_light_and_dark_radios_first()
    {
        var session = Services.GetRequiredService<SessionState>();
        session.ApplyLogin("sid", "oak", "a@b.c", "Ada", ["teacher"]);

        var cut = Render<Settings>();

        var radios = cut.FindAll("input[type=radio][name=appearance]");
        Assert.Equal(2, radios.Count);
        Assert.Equal("light", radios[0].GetAttribute("value"));
        Assert.Equal("dark", radios[1].GetAttribute("value"));
        Assert.Contains("theme-choice", cut.Markup);

        var appearanceAt = cut.Markup.IndexOf("theme-choice", StringComparison.Ordinal);
        var languageAt = cut.Markup.IndexOf(">Language<", StringComparison.Ordinal);
        Assert.True(appearanceAt >= 0);
        Assert.True(languageAt > appearanceAt);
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

    private sealed class SettingsApiHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            var json = path.Contains("/auth/me", StringComparison.OrdinalIgnoreCase)
                ? """{"userId":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee","email":"a@b.c","displayName":"Ada","roles":["teacher"],"preferredLanguage":"en","preferredTheme":"light"}"""
                : """{"defaultLanguage":"en"}""";

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
