using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SchoolsNet.Website.Components.Layout;
using SchoolsNet.Website.Components.Pages;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Pages;

/// <summary>UI-06 / UI-11 / TEST-03: public vs MIS chrome flags, content width, and density.</summary>
public sealed class Phase8Ui06LayoutTests : BunitContext
{
    public Phase8Ui06LayoutTests()
    {
        Services.AddLocalization();
        Services.AddSingleton<SessionState>();
        Services.AddSingleton<IHttpContextAccessor>(_ => new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext()
        });
        Services.AddSingleton<LanguageService>();
        Services.AddSingleton<ThemeService>();
        Services.AddSingleton<IConfiguration>(_ => new ConfigurationBuilder().Build());
        Services.AddSingleton(sp => new ApiClient(
            new HttpClient(new EmptyApiHandler()) { BaseAddress = new Uri("http://localhost:8080/") },
            sp.GetRequiredService<SessionState>()));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void Layout_uses_shared_shell_class_helper()
    {
        var layout = File.ReadAllText(Path.Combine(RepoRoot(), "src", "SchoolsNet.Website", "Components", "Layout", "MainLayout.razor"));
        Assert.Contains("PublicSiteChrome.ShellClass(Navigation.Uri)", layout);
        Assert.Contains("app-logo--school", layout);
        Assert.Contains("app-title", layout);
    }

    [Fact]
    public void Surfaces_share_type_and_use_distinct_content_width_and_density()
    {
        var css = File.ReadAllText(Path.Combine(RepoRoot(), "src", "SchoolsNet.Website", "wwwroot", "app.css"));
        var homeCss = File.ReadAllText(Path.Combine(RepoRoot(), "src", "SchoolsNet.Website", "Components", "Pages", "Home.razor.css"));

        Assert.Contains("font-family: \"Segoe UI\", system-ui, sans-serif", css);
        Assert.Contains("--app-mis-content-width: 72rem", css);
        Assert.Contains("--app-public-content-width: 88rem", css);
        Assert.Contains("--app-mis-main-padding:", css);
        Assert.Contains("--app-public-section-space:", css);
        Assert.Contains("max-width: var(--app-mis-content-width)", css);
        Assert.Contains("padding: var(--app-mis-main-padding)", css);
        Assert.Contains(".app-shell--public .app-main", css);
        Assert.Contains(".app-shell--mis .app-main", css);
        Assert.Contains("width: min(var(--app-public-content-width), calc(100% - 2rem))", homeCss);
        Assert.Contains("padding: var(--app-public-section-space) 0", homeCss);
        Assert.DoesNotContain("--app-public-content-width: 72rem", css);
    }

    [Fact]
    public void Public_home_uses_marketing_surface_not_mis_page_frame()
    {
        var cut = Render<Home>();
        Assert.Contains("school-home", cut.Markup);
        Assert.Contains("school-home__inner", cut.Markup);
        Assert.DoesNotContain("page-frame", cut.Markup);
    }

    [Fact]
    public void Login_and_mis_home_use_app_page_frame()
    {
        var login = Render<Login>();
        Assert.Contains("page-frame", login.Markup);
        Assert.Contains("form-grid", login.Markup);
        Assert.DoesNotContain("school-home", login.Markup);

        var mis = Render<AppHome>();
        Assert.Contains("page-frame", mis.Markup);
        Assert.DoesNotContain("school-home", mis.Markup);
    }

    [Fact]
    public void Edit_route_is_absent_and_would_be_header_only()
    {
        var pages = typeof(Home).Assembly.GetTypes()
            .SelectMany(type => type.GetCustomAttributes<RouteAttribute>(inherit: true)
                .Select(route => route.Template ?? string.Empty));
        Assert.DoesNotContain(pages, route =>
            route.Equals("/edit", StringComparison.OrdinalIgnoreCase)
            || route.StartsWith("/edit/", StringComparison.OrdinalIgnoreCase));
        Assert.True(PublicSiteChrome.HideSidebar("http://localhost:8081/edit"));
        Assert.DoesNotContain("app-shell--mis", PublicSiteChrome.ShellClass("http://localhost:8081/edit"));
    }

    [Fact]
    public void MainLayout_hides_sidebar_on_public_and_login_and_keeps_it_on_mis()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = Render<MainLayout>();

        Assert.Contains("app-shell--public", cut.Markup);
        Assert.Contains("app-shell--no-nav", cut.Markup);
        Assert.Empty(cut.FindAll("#app-sidebar"));
        Assert.Contains("app-logo--school", cut.Markup);

        navigation.NavigateTo("/login");
        Assert.Contains("app-shell--no-nav", cut.Markup);
        Assert.DoesNotContain("app-shell--public", cut.Markup);
        Assert.DoesNotContain("app-shell--mis", cut.Markup);
        Assert.Empty(cut.FindAll("#app-sidebar"));

        navigation.NavigateTo("/mis");
        Assert.Contains("app-shell--mis", cut.Markup);
        Assert.DoesNotContain("app-shell--no-nav", cut.Markup);
        Assert.DoesNotContain("app-shell--public", cut.Markup);
        Assert.Single(cut.FindAll("#app-sidebar"));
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

    private sealed class EmptyApiHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            var json = path.Contains("/auth/me", StringComparison.OrdinalIgnoreCase)
                ? """{"userId":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee","email":"a@b.c","displayName":"Ada","roles":["teacher"],"preferredLanguage":"en","preferredTheme":"light"}"""
                : """{"defaultLanguage":"en","disabledModules":[]}""";

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
