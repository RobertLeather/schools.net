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
        Assert.NotNull(cut.Find("select[name=pupil-year]"));
        Assert.Contains("Year 3", cut.Find("select[name=pupil-year]").TextContent);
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
            CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            var json = path.Contains("/tenants/current", StringComparison.Ordinal)
                ? """{"id":"11111111-1111-1111-1111-111111111111","slug":"oak","name":"Oak Primary","databaseName":"school_oak","phase":"Primary","status":"Active","defaultLanguage":"en","countryId":"22222222-2222-2222-2222-222222222222"}"""
                : path.Contains("/years", StringComparison.Ordinal)
                    ? """[{"yearId":"33333333-3333-3333-3333-333333333333","countryId":"22222222-2222-2222-2222-222222222222","name":"Year 3","sequence":5,"createdAt":"2026-01-01T00:00:00Z"}]"""
                    : "[]";

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
