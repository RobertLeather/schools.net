using System.Net;
using System.Net.Http;
using System.Text;
using Bunit;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SchoolsNet.Website.Components.Pages;
using SchoolsNet.Website.Services;

namespace SchoolsNet.Website.Tests.Pages;

public sealed class PupilNewPageTests : BunitContext
{
    public PupilNewPageTests()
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
            new HttpClient(new NoopApiHandler()) { BaseAddress = new Uri("http://localhost:8080/") },
            sp.GetRequiredService<SessionState>()));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void New_pupil_shows_two_column_editor_contacts_and_omits_phase1_sections()
    {
        var session = Services.GetRequiredService<SessionState>();
        session.ApplyLogin("sid", "oak", "a@b.c", "Ada", ["teacher"]);

        var cut = Render<PupilNew>();

        Assert.Equal("New Pupil", cut.Find("h1").TextContent.Trim());
        Assert.Contains("pupil-editor", cut.Markup);
        Assert.NotNull(cut.Find("input[name=pupil-given]"));
        Assert.NotNull(cut.Find("input[name=pupil-family]"));
        Assert.NotNull(cut.Find("input[name=pupil-preferred]"));
        Assert.Equal("date", cut.Find("input[name=pupil-dob]").GetAttribute("type"));
        Assert.NotNull(cut.Find("input[name=pupil-upn]"));
        Assert.NotNull(cut.Find("input[name=pupil-year]"));
        Assert.NotNull(cut.Find("input[name=pupil-reg]"));
        Assert.NotNull(cut.Find("#pupil-status"));
        Assert.Contains("Parent and carer contacts", cut.Markup);
        Assert.Contains("Save the pupil before linking contacts.", cut.Markup);
        Assert.DoesNotContain("AttendanceSummary", cut.Markup);
        Assert.DoesNotContain("SafeguardingContext", cut.Markup);
        Assert.DoesNotContain("id=\"pupil-attendance-heading\"", cut.Markup);
        Assert.DoesNotContain("id=\"pupil-behaviour-heading\"", cut.Markup);
        Assert.DoesNotContain("id=\"pupil-safeguarding-heading\"", cut.Markup);
    }

    private sealed class NoopApiHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("[]", Encoding.UTF8, "application/json")
            });
    }
}
